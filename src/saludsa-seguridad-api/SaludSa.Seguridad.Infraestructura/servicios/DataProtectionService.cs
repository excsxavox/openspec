using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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
    /// </summary>
    public static IServiceCollection AgregarDataProtection(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var keyVaultUri = configuration["KeyVault:VaultUri"];
        var blobStorageConnectionString = configuration["DataProtection:BlobStorageConnectionString"];
        var blobContainerName = configuration["DataProtection:BlobContainerName"] ?? "dataprotection-keys";
        var keyName = configuration["DataProtection:KeyName"] ?? "DataProtection-MasterKey";

        // Activar Data Protection como mecanismo estándar de cifrado e integridad
        // Esto evita cifrados "manuales" difíciles de auditar
        var dataProtectionBuilder = services.AddDataProtection()
            .SetApplicationName("SaludSa.Seguridad.Api")
            .SetDefaultKeyLifetime(TimeSpan.FromDays(90)); // Rotación automática cada 90 días

        // 1. PERSISTIR KEY RING EN BLOB STORAGE (compartido entre instancias)
        // Esto permite que múltiples instancias de la API compartan las mismas claves
        if (!string.IsNullOrEmpty(blobStorageConnectionString))
        {
            dataProtectionBuilder.PersistKeysToAzureBlobStorage(
                blobStorageConnectionString,
                blobContainerName,
                "keys.xml");
        }
        else
        {
            // Si no está configurado, el Key Ring se persistirá localmente
            // (no compartido entre instancias - solo para desarrollo)
        }

        // 2. PROTEGER (ENCRYPT) EL KEY RING USANDO KEY VAULT (Master Key)
        // El Key Ring en Blob Storage estará cifrado con la clave maestra de Key Vault
        if (!string.IsNullOrEmpty(keyVaultUri))
        {
            dataProtectionBuilder.ProtectKeysWithAzureKeyVault(
                new Uri(keyVaultUri),
                new Azure.Identity.DefaultAzureCredential());
        }

        // 3. PURPOSE STRINGS están definidos en PropositosCifrado.cs
        // Se usan al crear protectors: CreateProtector(PropositosCifrado.DatosUsuario)
        // Esto aísla los usos/ámbitos de cifrado por tipo de dato/escenario

        return services;
    }
}