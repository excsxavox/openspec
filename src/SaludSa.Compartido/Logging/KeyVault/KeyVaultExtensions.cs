using Azure.Identity;
using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Microsoft.Extensions.Configuration;
using System;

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
    /// Configuración requerida en appsettings.json (desarrollo local):
    /// <code>
    /// {
    ///   "KeyVault": {
    ///     "VaultUri": "https://kv-saludsa-dev.vault.azure.net/",
    ///     "TenantId": "tu-tenant-id",
    ///     "ClientId": "tu-client-id",
    ///     "ClientSecret": "tu-client-secret"
    ///   }
    /// }
    /// </code>
    /// 
    /// En Azure (producción): Usa Managed Identity automáticamente.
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
            Azure.Core.TokenCredential credential;

            // Detectar si estamos en Azure (App Service, VM, etc.)
            var estaEnAzure = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID")) ||
                              !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MSI_ENDPOINT")) ||
                              !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("IDENTITY_ENDPOINT"));

            // Si estamos en Azure, usar Managed Identity
            if (estaEnAzure)
            {
                Console.WriteLine("[KeyVault] Entorno Azure detectado. Usando Managed Identity.");
                credential = new ManagedIdentityCredential();
            }
            else
            {
                // En desarrollo local: usar credenciales de aplicación de Entra ID si están configuradas
                var tenantId = configuration["KeyVault:TenantId"];
                var clientId = configuration["KeyVault:ClientId"];
                var clientSecret = configuration["KeyVault:ClientSecret"];

                if (!string.IsNullOrWhiteSpace(tenantId) && 
                    !string.IsNullOrWhiteSpace(clientId) && 
                    !string.IsNullOrWhiteSpace(clientSecret))
                {
                    Console.WriteLine("[KeyVault] Usando credenciales de aplicación de Entra ID (Client Secret).");
                    credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
                }
                else
                {
                    // Fallback a DefaultAzureCredential solo si no hay credenciales configuradas
                    Console.WriteLine("[KeyVault] Advertencia: No se encontraron credenciales de aplicación. Usando DefaultAzureCredential.");
                    credential = new DefaultAzureCredential(new DefaultAzureCredentialOptions
                    {
                        ExcludeInteractiveBrowserCredential = true
                    });
                }
            }

            configuration.AddAzureKeyVault(new Uri(vaultUri), credential);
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

