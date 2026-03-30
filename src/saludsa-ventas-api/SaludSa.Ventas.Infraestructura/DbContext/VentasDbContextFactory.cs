using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Logging.KeyVault;
using System.IO;

namespace SaludSa.Ventas.Infraestructura.DbContext;

/// <summary>
/// Factory para crear instancias de VentasDbContext
/// Implementa tanto IDesignTimeDbContextFactory (para migraciones) como IDbContextFactory (para runtime y paralelización)
/// </summary>
public class VentasDbContextFactory : IDesignTimeDbContextFactory<VentasDbContext>, IDbContextFactory<VentasDbContext>
{
    private readonly IServicioKeyVault? _servicioKeyVault;
    private readonly IConfiguration? _configuration;
    private readonly string? _nombreSecreto;

    /// <summary>
    /// Constructor para runtime (inyección de dependencias)
    /// </summary>
    public VentasDbContextFactory(
        IServicioKeyVault servicioKeyVault,
        IConfiguration configuration)
    {
        _servicioKeyVault = servicioKeyVault ?? throw new ArgumentNullException(nameof(servicioKeyVault));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        
        _nombreSecreto = _configuration["KeyVault:VentasConnectionSecret"] 
            ?? throw new InvalidOperationException(
                "No se encontró la configuración de KeyVault:VentasConnectionSecret en appsettings.json");
    }

    /// <summary>
    /// Constructor sin parámetros para diseño (migraciones)
    /// </summary>
    public VentasDbContextFactory()
    {
    }

    /// <summary>
    /// Crea el DbContext para tiempo de diseño (migraciones)
    /// </summary>
    public VentasDbContext CreateDbContext(string[] args)
    {
        // Construir configuración desde appsettings.Development.json
        var currentDir = Directory.GetCurrentDirectory();
        var apiProjectPath = Path.Combine(currentDir, "src", "saludsa-ventas-api", "SaludSa.Ventas.Api");
        
        // Si no existe, intentar desde el directorio actual (cuando se ejecuta desde la carpeta del proyecto)
        if (!Directory.Exists(apiProjectPath))
        {
            apiProjectPath = Path.Combine(currentDir, "..", "SaludSa.Ventas.Api");
        }
        
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .SetBasePath(apiProjectPath)
            .AddJsonFile("appsettings.Development.json", optional: false, reloadOnChange: true)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
            .Build();

        // En design time (migraciones): priorizar ConnectionStrings:VentasDb para no depender de Key Vault
        var connectionString = configuration["ConnectionStrings:VentasDb"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Fallback: obtener desde Key Vault
            var keyVaultUrl = configuration["KeyVault:UrlKeyVault"];
            var tenantId = configuration["KeyVault:TenantId"];
            var clientId = configuration["KeyVault:ClientId"];
            var clientSecret = configuration["KeyVault:ClientSecret"];
            var connectionSecretName = configuration["KeyVault:VentasConnectionSecret"];

            if (string.IsNullOrEmpty(keyVaultUrl))
            {
                throw new InvalidOperationException(
                    "No se encontró la configuración de KeyVault:UrlKeyVault en appsettings.Development.json");
            }

            if (string.IsNullOrEmpty(connectionSecretName))
            {
                throw new InvalidOperationException(
                    "No se encontró la configuración de KeyVault:VentasConnectionSecret en appsettings.Development.json");
            }

            var credential = CrearCredencial(tenantId, clientId, clientSecret);
            var secretClient = new SecretClient(new Uri(keyVaultUrl), credential);
            var connectionStringSecret = secretClient.GetSecret(connectionSecretName);
            connectionString = connectionStringSecret.Value.Value;

            if (string.IsNullOrEmpty(connectionString))
            {
                throw new InvalidOperationException(
                    $"No se encontró el secreto '{connectionSecretName}' en Key Vault o está vacío");
            }
        }

        // Configurar DbContext con la cadena de conexión de Key Vault
        var builder = new DbContextOptionsBuilder<VentasDbContext>();
        builder.UseSqlServer(connectionString, sqlOptions =>
        {
            sqlOptions.CommandTimeout(30);
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
            sqlOptions.MigrationsAssembly(typeof(VentasDbContext).Assembly.FullName);
        });
        // Permitir aplicar migraciones aunque el snapshot y el modelo en código difieran levemente (ej. índices)
        builder.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));

        return new VentasDbContext(builder.Options);
    }

    /// <summary>
    /// Crea el DbContext para runtime (sincrónico)
    /// </summary>
    public VentasDbContext CreateDbContext()
    {
        return CreateDbContextAsync().GetAwaiter().GetResult();
    }

    /// <summary>
    /// Crea el DbContext para runtime (asíncrono) - usado para paralelización
    /// </summary>
    public async Task<VentasDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
    {
        if (_servicioKeyVault == null || _configuration == null || string.IsNullOrEmpty(_nombreSecreto))
        {
            throw new InvalidOperationException(
                "VentasDbContextFactory no está configurado correctamente. " +
                "Este método solo está disponible cuando el factory se crea mediante inyección de dependencias.");
        }

        // Misma prioridad que Program.cs (AddDbContext): Key Vault (VentasConnectionSecret) y respaldo ConnectionStrings:VentasDb.
        var cadenaConexion = await _servicioKeyVault.ObtenerSecretoAsync(_nombreSecreto);
        if (string.IsNullOrWhiteSpace(cadenaConexion))
        {
            cadenaConexion = _configuration["ConnectionStrings:VentasDb"];
        }

        if (string.IsNullOrEmpty(cadenaConexion))
        {
            throw new InvalidOperationException(
                $"No hay cadena de conexión: el secreto '{_nombreSecreto}' en Key Vault está vacío o no existe, " +
                "y ConnectionStrings:VentasDb tampoco está definida.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<VentasDbContext>();
        optionsBuilder.UseSqlServer(cadenaConexion, sqlOptions =>
        {
            sqlOptions.CommandTimeout(120); // Aumentado a 2 minutos para operaciones que incluyen descarga de imágenes
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
            sqlOptions.MigrationsAssembly(typeof(VentasDbContext).Assembly.FullName);
        });

        return new VentasDbContext(optionsBuilder.Options);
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

        // En desarrollo local: validar que las credenciales estén configuradas
        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new InvalidOperationException(
                "No se encontró la configuración de KeyVault:ClientId en appsettings.Development.json");
        }

        if (string.IsNullOrWhiteSpace(clientSecret))
        {
            throw new InvalidOperationException(
                "No se encontró la configuración de KeyVault:ClientSecret en appsettings.Development.json");
        }

        if (string.IsNullOrWhiteSpace(tenantId))
        {
            throw new InvalidOperationException(
                "No se encontró la configuración de KeyVault:TenantId en appsettings.Development.json");
        }

        return new ClientSecretCredential(tenantId, clientId, clientSecret);
    }
}
