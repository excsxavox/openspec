using Azure.Core;
using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.KeyVault;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Seguridad.Infraestructura.Servicios;

/// <summary>
/// Servicio para configurar ASP.NET Core Data Protection.
/// 
/// Data Protection es el mecanismo estándar de cifrado e integridad de ASP.NET Core.
/// Evita cifrados "manuales" difíciles de auditar y proporciona:
/// - Cifrado seguro y auditado
/// - Rotación automática de claves
/// - Integridad de datos
/// - Aislamiento por Purpose Strings
/// </summary>
public static class DataProtectionService
{
    /// <summary>
    /// Configura Data Protection con Azure Key Vault y Blob Storage.
    /// 
    /// Configuración:
    /// 1. Persiste el Key Ring en Blob Storage (compartido entre instancias)
    /// 2. Protege (encrypt) el Key Ring usando Key Vault (Master Key)
    /// 3. Define Purpose Strings para aislar usos/ámbitos de cifrado
    /// 
    /// Soporta autenticación con:
    /// - Managed Identity (cuando está en Azure)
    /// - Service Principal (con ClientId/ClientSecret/TenantId)
    /// - DefaultAzureCredential (Azure CLI para desarrollo local)
    /// </summary>
    public static IServiceCollection AgregarDataProtection(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Obtener logger y entorno de forma segura sin construir el ServiceProvider completo
        var serviceProvider = services.BuildServiceProvider();
        var loggerEventGrid = serviceProvider.GetService<ILoggerPort>();
        var webHostEnvironment = serviceProvider.GetService<IWebHostEnvironment>();

        var keyVaultUri = configuration["KeyVault:VaultUri"];
        var usarManagedIdentity = configuration.GetValue<bool>("KeyVault:UsarManagedIdentity", false);
        var blobStorageConnectionString = configuration["DataProtection:BlobStorageConnectionString"];
        var blobStorageConnectionStringSecretName = configuration["DataProtection:BlobStorageConnectionStringSecretName"];
        var blobStorageAccountName = configuration["DataProtection:BlobStorageAccountName"];
        var blobContainerName = configuration["DataProtection:BlobContainerName"] ?? "dataprotection-keys";
        var keyName = configuration["DataProtection:KeyName"] ?? "DataProtection-MasterKey";
        var skipAzure = configuration.GetValue<bool>("DataProtection:SkipAzure", false);

        // Intentar obtener connection string desde Key Vault si está configurado.
        blobStorageConnectionString = ObtenerBlobConnectionStringDesdeKeyVaultSiAplica(
            skipAzure,
            blobStorageConnectionString,
            blobStorageConnectionStringSecretName,
            keyVaultUri,
            serviceProvider,
            webHostEnvironment,
            loggerEventGrid)
            ?? blobStorageConnectionString;

        // Solo crear credencial de Azure cuando vayamos a usar Blob/Key Vault con cuenta o vault URI.
        // SkipAzure (p. ej. en pruebas de integración) evita cualquier uso de credenciales de Azure.
        var necesitaCredencial = !skipAzure && (!string.IsNullOrEmpty(blobStorageAccountName) || !string.IsNullOrEmpty(keyVaultUri));
        TokenCredential? credential = null;
        if (necesitaCredencial)
        {
            var estaEnAzure = EstaEnAzure();
            credential = CrearCredencial(configuration, estaEnAzure, usarManagedIdentity);
        }

        // Activar Data Protection como mecanismo estándar de cifrado e integridad
        // Esto evita cifrados "manuales" difíciles de auditar
        var dataProtectionBuilder = services.AddDataProtection()
            .SetApplicationName("SaludSa.Seguridad.Api")
            .SetDefaultKeyLifetime(TimeSpan.FromDays(90)); // Rotación automática cada 90 días

        // 1. PERSISTIR KEY RING EN BLOB STORAGE (compartido entre instancias)
        // Esto permite que múltiples instancias de la API compartan las mismas claves
        if (!string.IsNullOrEmpty(blobStorageConnectionString))
        {
            // Usar connection string (desarrollo o cuando se especifica explícitamente)
            dataProtectionBuilder.PersistKeysToAzureBlobStorage(
                blobStorageConnectionString,
                blobContainerName,
                "keys.xml");
        }
        else if (!skipAzure && !string.IsNullOrEmpty(blobStorageAccountName) && credential != null)
        {
            // Usar Managed Identity o credenciales de Azure AD
            // Usar la sobrecarga que acepta Uri y TokenCredential
            var blobUri = new Uri($"https://{blobStorageAccountName}.blob.core.windows.net/{blobContainerName}/keys.xml");
            
            dataProtectionBuilder.PersistKeysToAzureBlobStorage(blobUri, credential);
        }

        // 2. PROTEGER (ENCRYPT) EL KEY RING USANDO KEY VAULT (Master Key)
        // El Key Ring en Blob Storage estará cifrado con la clave maestra de Key Vault
        if (!skipAzure && !string.IsNullOrEmpty(keyVaultUri) && credential != null)
        {
            // Construir el URI completo de la clave en Key Vault
            // Formato: https://{vault-name}.vault.azure.net/keys/{key-name}
            var vaultUri = new Uri(keyVaultUri);
            var keyUri = new Uri(vaultUri, $"keys/{keyName}");
            
            dataProtectionBuilder.ProtectKeysWithAzureKeyVault(
                keyUri,
                credential);
        }

        // 3. PURPOSE STRINGS están definidos en PropositosCifrado.cs
        // Se usan al crear protectors: CreateProtector(PropositosCifrado.DatosUsuario)
        // Esto aísla los usos/ámbitos de cifrado por tipo de dato/escenario

        return services;
    }

    /// <summary>
    /// Intenta obtener la connection string de Blob Storage desde Key Vault cuando aplica.
    /// Devuelve null si no debe intentarse o si no se obtiene (en Development/Testing no se relanza).
    /// </summary>
    private static string? ObtenerBlobConnectionStringDesdeKeyVaultSiAplica(
        bool skipAzure,
        string? blobStorageConnectionString,
        string? blobStorageConnectionStringSecretName,
        string? keyVaultUri,
        IServiceProvider serviceProvider,
        IWebHostEnvironment? webHostEnvironment,
        ILoggerPort? loggerEventGrid)
    {
        if (skipAzure ||
            !string.IsNullOrEmpty(blobStorageConnectionString) ||
            string.IsNullOrEmpty(blobStorageConnectionStringSecretName) ||
            string.IsNullOrEmpty(keyVaultUri))
        {
            return null;
        }

        try
        {
            var keyVaultService = serviceProvider.GetService<IServicioKeyVault>();
            if (keyVaultService == null)
                return null;

            return keyVaultService.ObtenerSecretoAsync(blobStorageConnectionStringSecretName)
                .GetAwaiter()
                .GetResult();
        }
        catch (Exception ex)
        {
            var esEntornoSinKeyVault = webHostEnvironment?.IsDevelopment() == true
                || string.Equals(webHostEnvironment?.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase);

            loggerEventGrid?.Error("Error al obtener Blob Storage connection string desde Key Vault", ex, new Dictionary<string, string>
            {
                { "SecretName", blobStorageConnectionStringSecretName ?? "N/A" }
            });

            if (!esEntornoSinKeyVault)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener la connection string del Blob Storage desde Key Vault. " +
                    $"Secret: {blobStorageConnectionStringSecretName}. Error: {ex.Message}", ex);
            }

            return null;
        }
    }

    /// <summary>
    /// Valida que la configuración de Data Protection sea adecuada para el entorno.
    /// En producción, requiere Key Vault y Blob Storage configurados.
    /// </summary>
    public static void ValidarConfiguracion(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILoggerPort loggerEventGrid)
    {
        var keyVaultUri = configuration["KeyVault:VaultUri"];
        var blobStorageConnectionString = configuration["DataProtection:BlobStorageConnectionString"];
        var blobStorageConnectionStringSecretName = configuration["DataProtection:BlobStorageConnectionStringSecretName"];
        var blobStorageAccountName = configuration["DataProtection:BlobStorageAccountName"];
        var estaEnAzure = EstaEnAzure();

        // Si hay un secret name configurado pero no connection string, intentar obtenerlo desde Key Vault
        if (string.IsNullOrEmpty(blobStorageConnectionString) && !string.IsNullOrEmpty(blobStorageConnectionStringSecretName))
        {
            // Nota: En validación no podemos acceder a IServicioKeyVault fácilmente,
            // pero la validación se ejecuta después de que los servicios están configurados
            // Por ahora, solo validamos que al menos uno de los métodos esté configurado
        }

        // En producción (o en Azure), validar que estén configurados los servicios necesarios.
        // No exigir Key Vault/Blob en Development ni en Testing (p. ej. pruebas de integración en CI).
        var esEntornoLocalOTesting = environment.IsDevelopment()
            || string.Equals(environment.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase);
        if ((!esEntornoLocalOTesting || estaEnAzure))
        {
            var errores = new List<string>();

            if (string.IsNullOrEmpty(keyVaultUri))
            {
                errores.Add("KeyVault:VaultUri debe estar configurado en producción");
            }

            if (string.IsNullOrEmpty(blobStorageConnectionString) && 
                string.IsNullOrEmpty(blobStorageConnectionStringSecretName) &&
                string.IsNullOrEmpty(blobStorageAccountName))
            {
                errores.Add(
                    "DataProtection:BlobStorageConnectionString, DataProtection:BlobStorageConnectionStringSecretName " +
                    "o DataProtection:BlobStorageAccountName debe estar configurado en producción");
            }

            if (errores.Count > 0)
            {
                var mensaje = $"Configuración de Data Protection incompleta para producción:\n{string.Join("\n", errores)}";
                loggerEventGrid?.Error("Configuración de Data Protection incompleta para producción", new InvalidOperationException(mensaje), new Dictionary<string, string>
                {
                    { "Errores", string.Join("; ", errores) }
                });
                throw new InvalidOperationException(mensaje);
            }
        }
    }

    /// <summary>
    /// Detecta si la aplicación está ejecutándose en Azure (App Service, VM, etc.)
    /// </summary>
    private static bool EstaEnAzure()
    {
        return !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID")) ||
               !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MSI_ENDPOINT")) ||
               !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("IDENTITY_ENDPOINT"));
    }

    /// <summary>
    /// Crea la credencial apropiada según la configuración y el entorno.
    /// - Azure + UsarManagedIdentity=true: ManagedIdentityCredential
    /// - Azure + UsarManagedIdentity=false: DefaultAzureCredential
    /// - Local + ClientSecret configurado: ClientSecretCredential (Service Principal)
    /// - Local sin ClientSecret: DefaultAzureCredential (Azure CLI)
    /// </summary>
    private static TokenCredential CrearCredencial(
        IConfiguration configuration,
        bool estaEnAzure,
        bool usarManagedIdentity)
    {
        // Si estamos en Azure y se solicita Managed Identity, usarla
        if (estaEnAzure && usarManagedIdentity)
        {
            return new ManagedIdentityCredential();
        }

        // En desarrollo local o cuando no se usa Managed Identity:
        // Intentar usar Service Principal si está configurado
        var tenantId = configuration["KeyVault:TenantId"];
        var clientId = configuration["KeyVault:ClientId"];
        var clientSecret = configuration["KeyVault:ClientSecret"];

        if (!string.IsNullOrWhiteSpace(tenantId) &&
            !string.IsNullOrWhiteSpace(clientId) &&
            !string.IsNullOrWhiteSpace(clientSecret))
        {
            return new ClientSecretCredential(tenantId, clientId, clientSecret);
        }

        // Fallback a DefaultAzureCredential (intenta Azure CLI, Visual Studio, etc.)
        return new DefaultAzureCredential(new DefaultAzureCredentialOptions
        {
            ExcludeInteractiveBrowserCredential = true
        });
    }
}