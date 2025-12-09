using Azure.Identity;
using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Microsoft.Extensions.Configuration;

namespace SaludSa.Compartido.Infraestructura;

/// <summary>
/// Extensiones para configurar Azure Key Vault como proveedor de configuración.
/// Permite cargar secrets de Key Vault de forma transparente en IConfiguration.
/// </summary>
public static class KeyVaultExtensions
{
    /// <summary>
    /// Agrega Azure Key Vault como proveedor de configuración.
    /// Los secrets de Key Vault estarán disponibles como configuración normal.
    /// 
    /// Ejemplo de uso en Program.cs:
    /// <code>
    /// builder.Configuration.AddKeyVaultIfConfigured();
    /// </code>
    /// 
    /// Configuración requerida en appsettings.json:
    /// <code>
    /// {
    ///   "KeyVault": {
    ///     "VaultUri": "https://kv-saludsa-dev.vault.azure.net/"
    ///   }
    /// }
    /// </code>
    /// </summary>
    /// <param name="configuration">ConfigurationManager del builder</param>
    /// <returns>ConfigurationManager para encadenar</returns>
    public static ConfigurationManager AddKeyVaultIfConfigured(this ConfigurationManager configuration)
    {
        var vaultUri = configuration["KeyVault:VaultUri"];
        
        if (string.IsNullOrEmpty(vaultUri))
        {
            // Key Vault no configurado, continuar sin él (desarrollo local)
            Console.WriteLine("[KeyVault] VaultUri no configurado. Usando configuración local.");
            return configuration;
        }

        try
        {
            // Usar DefaultAzureCredential que soporta:
            // - Managed Identity (en Azure)
            // - Azure CLI (desarrollo local)
            // - Visual Studio credential
            // - Environment variables
            configuration.AddAzureKeyVault(
                new Uri(vaultUri),
                new DefaultAzureCredential());
            
            Console.WriteLine($"[KeyVault] Conectado exitosamente a: {vaultUri}");
        }
        catch (Exception ex)
        {
            // Si falla la conexión a Key Vault, loguear y continuar
            // Esto permite que la aplicación funcione en desarrollo sin Key Vault
            Console.WriteLine($"[KeyVault] Error al conectar: {ex.Message}");
            Console.WriteLine("[KeyVault] Continuando con configuración local.");
        }

        return configuration;
    }

    /// <summary>
    /// Verifica si Key Vault está configurado y accesible.
    /// Útil para diagnóstico.
    /// </summary>
    /// <param name="configuration">IConfiguration</param>
    /// <returns>True si Key Vault está configurado</returns>
    public static bool IsKeyVaultConfigured(this IConfiguration configuration)
    {
        var vaultUri = configuration["KeyVault:VaultUri"];
        return !string.IsNullOrEmpty(vaultUri);
    }
}

