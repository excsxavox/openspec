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
        // Obtener logger de forma segura sin construir el ServiceProvider completo
        var loggerFactory = services.BuildServiceProvider().GetService<ILoggerFactory>();
        var logger = loggerFactory?.CreateLogger("SaludSa.Seguridad.Infraestructura.Servicios.DataProtectionService");
        
        var keyVaultUri = configuration["KeyVault:VaultUri"];
        var usarManagedIdentity = configuration.GetValue<bool>("KeyVault:UsarManagedIdentity", false);
        var blobStorageConnectionString = configuration["DataProtection:BlobStorageConnectionString"];
        var blobStorageConnectionStringSecretName = configuration["DataProtection:BlobStorageConnectionStringSecretName"];
        var blobStorageAccountName = configuration["DataProtection:BlobStorageAccountName"];
        var blobContainerName = configuration["DataProtection:BlobContainerName"] ?? "dataprotection-keys";
        var keyName = configuration["DataProtection:KeyName"] ?? "DataProtection-MasterKey";

        // Intentar obtener connection string desde Key Vault si está configurado
        if (string.IsNullOrEmpty(blobStorageConnectionString) && !string.IsNullOrEmpty(blobStorageConnectionStringSecretName))
        {
            try
            {
                var serviceProvider = services.BuildServiceProvider();
                var keyVaultService = serviceProvider.GetService<IServicioKeyVault>();
                
                if (keyVaultService != null)
                {
                    logger?.LogInformation(
                        "Obteniendo Blob Storage connection string desde Key Vault. Secret: {SecretName}",
                        blobStorageConnectionStringSecretName);
                    
                    blobStorageConnectionString = keyVaultService.ObtenerSecretoAsync(blobStorageConnectionStringSecretName)
                        .GetAwaiter()
                        .GetResult();
                    
                    logger?.LogInformation("Connection string obtenida exitosamente desde Key Vault");
                }
                else
                {
                    logger?.LogWarning(
                        "IServicioKeyVault no está disponible. No se puede obtener connection string desde Key Vault. " +
                        "Asegúrate de que el servicio esté registrado antes de llamar a AgregarDataProtection.");
                }
            }
            catch (Exception ex)
            {
                logger?.LogError(ex,
                    "Error al obtener Blob Storage connection string desde Key Vault. Secret: {SecretName}",
                    blobStorageConnectionStringSecretName);
                throw new InvalidOperationException(
                    $"No se pudo obtener la connection string del Blob Storage desde Key Vault. " +
                    $"Secret: {blobStorageConnectionStringSecretName}. Error: {ex.Message}", ex);
            }
        }

        // Detectar si estamos en Azure
        var estaEnAzure = EstaEnAzure();

        // Crear credencial apropiada según el entorno
        TokenCredential credential = CrearCredencial(configuration, estaEnAzure, usarManagedIdentity, logger);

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
            logger?.LogInformation("Configurando Data Protection con Blob Storage usando Connection String");
            dataProtectionBuilder.PersistKeysToAzureBlobStorage(
                blobStorageConnectionString,
                blobContainerName,
                "keys.xml");
        }
        else if (!string.IsNullOrEmpty(blobStorageAccountName))
        {
            // Usar Managed Identity o credenciales de Azure AD
            logger?.LogInformation(
                "Configurando Data Protection con Blob Storage usando credenciales de Azure AD. Account: {AccountName}",
                blobStorageAccountName);
            
            // Usar la sobrecarga que acepta Uri y TokenCredential
            var blobUri = new Uri($"https://{blobStorageAccountName}.blob.core.windows.net/{blobContainerName}/keys.xml");
            
            dataProtectionBuilder.PersistKeysToAzureBlobStorage(blobUri, credential);
        }
        else
        {
            // Si no está configurado, el Key Ring se persistirá localmente
            // (no compartido entre instancias - solo para desarrollo)
            logger?.LogWarning(
                "Blob Storage no configurado. El Key Ring se persistirá localmente. " +
                "Esto NO es adecuado para producción con múltiples instancias.");
        }

        // 2. PROTEGER (ENCRYPT) EL KEY RING USANDO KEY VAULT (Master Key)
        // El Key Ring en Blob Storage estará cifrado con la clave maestra de Key Vault
        if (!string.IsNullOrEmpty(keyVaultUri))
        {
            // Construir el URI completo de la clave en Key Vault
            // Formato: https://{vault-name}.vault.azure.net/keys/{key-name}
            var vaultUri = new Uri(keyVaultUri);
            var keyUri = new Uri(vaultUri, $"keys/{keyName}");
            
            logger?.LogInformation(
                "Configurando protección del Key Ring con Azure Key Vault. " +
                "Key Vault: {KeyVaultUri}, Clave: {KeyName}, URI completo: {KeyUri}. " +
                "Credencial: {CredencialTipo}",
                keyVaultUri,
                keyName,
                keyUri,
                estaEnAzure && usarManagedIdentity ? "Managed Identity" : "Service Principal/DefaultAzureCredential");
            
            dataProtectionBuilder.ProtectKeysWithAzureKeyVault(
                keyUri,
                credential);
        }
        else
        {
            logger?.LogWarning(
                "Azure Key Vault no configurado. El Key Ring NO estará protegido con una clave maestra. " +
                "Esto NO es adecuado para producción.");
        }

        // 3. PURPOSE STRINGS están definidos en PropositosCifrado.cs
        // Se usan al crear protectors: CreateProtector(PropositosCifrado.DatosUsuario)
        // Esto aísla los usos/ámbitos de cifrado por tipo de dato/escenario

        return services;
    }

    /// <summary>
    /// Valida que la configuración de Data Protection sea adecuada para el entorno.
    /// En producción, requiere Key Vault y Blob Storage configurados.
    /// </summary>
    public static void ValidarConfiguracion(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger logger)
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

        // En producción, validar que estén configurados los servicios necesarios
        if (!environment.IsDevelopment() || estaEnAzure)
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

            if (errores.Any())
            {
                var mensaje = $"Configuración de Data Protection incompleta para producción:\n{string.Join("\n", errores)}";
                logger.LogError(mensaje);
                throw new InvalidOperationException(mensaje);
            }

            logger.LogInformation(
                "Configuración de Data Protection validada correctamente. " +
                "Key Vault: {KeyVaultUri}, Blob Storage: {BlobStorageConfigurado}",
                keyVaultUri,
                !string.IsNullOrEmpty(blobStorageConnectionString) ? "Connection String" : $"Account Name: {blobStorageAccountName}");
        }
        else
        {
            logger.LogInformation(
                "Entorno de desarrollo detectado. La validación de configuración de producción se omite.");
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
        bool usarManagedIdentity,
        ILogger? logger)
    {
        // Si estamos en Azure y se solicita Managed Identity, usarla
        if (estaEnAzure && usarManagedIdentity)
        {
            logger?.LogInformation("Usando Managed Identity para autenticación con servicios de Azure");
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
            logger?.LogInformation("Usando Service Principal (ClientSecretCredential) para autenticación");
            return new ClientSecretCredential(tenantId, clientId, clientSecret);
        }

        // Fallback a DefaultAzureCredential (intenta Azure CLI, Visual Studio, etc.)
        logger?.LogInformation(
            "Usando DefaultAzureCredential para autenticación (intentará Azure CLI, Visual Studio, etc.)");
        return new DefaultAzureCredential(new DefaultAzureCredentialOptions
        {
            ExcludeInteractiveBrowserCredential = true
        });
    }
}