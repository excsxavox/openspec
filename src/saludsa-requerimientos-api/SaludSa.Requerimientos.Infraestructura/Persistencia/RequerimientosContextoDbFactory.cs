using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace SaludSa.Requerimientos.Infraestructura.Persistencia;

/// <summary>
/// Factory para crear el DbContext en tiempo de diseño (migraciones)
/// Lee la cadena de conexión desde Azure Key Vault o appsettings.Development.json
/// </summary>
public class RequerimientosContextoDbFactory : IDesignTimeDbContextFactory<RequerimientosContextoDb>
{
    /// <summary>
    /// Crea una instancia del DbContext para migraciones
    /// </summary>
    /// <param name="args">Argumentos de línea de comandos</param>
    /// <returns>Instancia configurada del DbContext</returns>
    /// <exception cref="InvalidOperationException">Si no se puede obtener la configuración de conexión</exception>
    public RequerimientosContextoDb CreateDbContext(string[] args)
    {
        // Construir configuración desde appsettings.Development.json
        var currentDir = Directory.GetCurrentDirectory();
        var apiProjectPath = Path.Combine(currentDir, "src", "saludsa-requerimientos-api", "SaludSa.Requerimientos.Api");
        
        // Si no existe, intentar desde el directorio actual (cuando se ejecuta desde la carpeta del proyecto)
        if (!Directory.Exists(apiProjectPath))
        {
            apiProjectPath = Path.Combine(currentDir, "..", "SaludSa.Requerimientos.Api");
        }
        
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .SetBasePath(apiProjectPath)
            .AddJsonFile("appsettings.Development.json", optional: false, reloadOnChange: true)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
            .Build();

        // Obtener configuración de Key Vault
        var keyVaultUrl = configuration["KeyVault:UrlKeyVault"];
        var tenantId = configuration["KeyVault:TenantId"];
        var clientId = configuration["KeyVault:ClientId"];
        var clientSecret = configuration["KeyVault:ClientSecret"];
        var connectionSecretName = configuration["KeyVault:RequerimientosConnectionSecret"] 
            ?? "RequerimientosDatabase";

        string connectionString;

        // Si hay Key Vault configurado, intentar obtener desde allí
        if (!string.IsNullOrEmpty(keyVaultUrl))
        {
            try
            {
                // Crear credencial para Key Vault
                Azure.Core.TokenCredential credential = CrearCredencial(tenantId, clientId, clientSecret);

                // Obtener cadena de conexión desde Key Vault
                var secretClient = new SecretClient(new Uri(keyVaultUrl), credential);
                var connectionStringSecret = secretClient.GetSecret(connectionSecretName);
                connectionString = connectionStringSecret.Value.Value;

                if (string.IsNullOrEmpty(connectionString))
                {
                    throw new InvalidOperationException(
                        $"No se encontró el secreto '{connectionSecretName}' en Key Vault o está vacío");
                }
            }
            catch (Exception ex)
            {
                // Si falla Key Vault, intentar desde ConnectionStrings
                connectionString = configuration.GetConnectionString("RequerimientosDatabase") 
                    ?? throw new InvalidOperationException(
                        $"No se pudo obtener la cadena de conexión desde Key Vault ni desde ConnectionStrings. Error: {ex.Message}");
            }
        }
        else
        {
            // Usar ConnectionStrings directamente
            connectionString = configuration.GetConnectionString("RequerimientosDatabase") 
                ?? throw new InvalidOperationException(
                    "No se encontró la configuración de conexión en ConnectionStrings:RequerimientosDatabase");
        }

        // Configurar DbContext con la cadena de conexión
        var builder = new DbContextOptionsBuilder<RequerimientosContextoDb>();
        builder.UseSqlServer(connectionString, sqlOptions =>
        {
            sqlOptions.CommandTimeout(30);
            sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
            sqlOptions.MigrationsAssembly(typeof(RequerimientosContextoDb).Assembly.FullName);
        });

        return new RequerimientosContextoDb(builder.Options);
    }

    /// <summary>
    /// Crea la credencial apropiada según la configuración y el entorno
    /// </summary>
    private static Azure.Core.TokenCredential CrearCredencial(string? tenantId, string? clientId, string? clientSecret)
    {
        // Detectar si estamos en Azure
        var estaEnAzure = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID")) ||
                          !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("MSI_ENDPOINT")) ||
                          !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("IDENTITY_ENDPOINT"));

        // Si estamos en Azure, usar Managed Identity
        if (estaEnAzure)
        {
            return new ManagedIdentityCredential();
        }

        // En desarrollo local: usar credenciales de aplicación de Entra ID si están configuradas
        if (!string.IsNullOrWhiteSpace(clientId) && 
            !string.IsNullOrWhiteSpace(clientSecret) && 
            !string.IsNullOrWhiteSpace(tenantId))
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
