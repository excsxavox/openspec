using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace SaludSa.Autenticacion.Infraestructura.Persistencia;

/// <summary>
/// Factory para crear el DbContext en tiempo de diseño (migraciones)
/// Lee la cadena de conexión desde Azure Key Vault
/// </summary>
public class AutenticacionContextoDbFactory : IDesignTimeDbContextFactory<AutenticacionContextoDb>
{
    /// <summary>
    /// Crea una instancia del DbContext para migraciones
    /// </summary>
    /// <param name="args">Argumentos de línea de comandos</param>
    /// <returns>Instancia configurada del DbContext</returns>
    /// <exception cref="InvalidOperationException">Si no se puede obtener la configuración de conexión</exception>
    public AutenticacionContextoDb CreateDbContext(string[] args)
    {
        // Construir configuración desde appsettings.Development.json
        var currentDir = Directory.GetCurrentDirectory();
        var apiProjectPath = Path.Combine(currentDir, "src", "saludsa-autenticacion-api", "SaludSa.Autenticacion.Api");
        
        // Si no existe, intentar desde el directorio actual (cuando se ejecuta desde la carpeta del proyecto)
        if (!Directory.Exists(apiProjectPath))
        {
            apiProjectPath = Path.Combine(currentDir, "..", "SaludSa.Autenticacion.Api");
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
        var connectionSecretName = configuration["KeyVault:ConnectionSecret"]
            ?? throw new InvalidOperationException(
                "La configuración 'KeyVault:ConnectionSecret' es requerida. Agregue esta configuración en appsettings.Development.json");

        if (string.IsNullOrEmpty(keyVaultUrl))
        {
            throw new InvalidOperationException(
                "No se encontró la configuración de KeyVault:UrlKeyVault en appsettings.Development.json");
        }

        // Crear credencial para Key Vault
        Azure.Core.TokenCredential credential = CrearCredencial(tenantId, clientId, clientSecret);

        // Obtener cadena de conexión desde Key Vault
        var secretClient = new SecretClient(new Uri(keyVaultUrl), credential);
        var connectionStringSecret = secretClient.GetSecret(connectionSecretName);
        var connectionString = connectionStringSecret.Value.Value;

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException(
                $"No se encontró el secreto '{connectionSecretName}' en Key Vault o está vacío");
        }

        // Configurar DbContext con la cadena de conexión de Key Vault
        var builder = new DbContextOptionsBuilder<AutenticacionContextoDb>();
        builder.UseSqlServer(connectionString, sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null);
            sqlOptions.CommandTimeout(30);
            sqlOptions.MigrationsAssembly(typeof(AutenticacionContextoDb).Assembly.FullName);
        });

        return new AutenticacionContextoDb(builder.Options);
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
