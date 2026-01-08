using Azure.Core;
using Azure.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;

namespace SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

/// <summary>
/// Factory para crear DbContext de Entity Framework Core conectado a Microsoft Fabric
/// </summary>
/// <typeparam name="TContext">Tipo del DbContext</typeparam>
public class FabricDbContextFactory<TContext> : IFabricDbContextFactory<TContext> where TContext : DbContext
{
    private readonly FabricConnectionOptions _options;
    private readonly TokenCredential? _tokenCredential;
    private readonly Func<DbContextOptions<TContext>, TContext> _contextFactory;
    private readonly string _connectionString;
    private readonly ILogger<FabricDbContextFactory<TContext>>? _logger;

    public FabricDbContextFactory(
        FabricConnectionOptions options,
        Func<DbContextOptions<TContext>, TContext> contextFactory,
        ILogger<FabricDbContextFactory<TContext>>? logger = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        _logger = logger;
        
        // Validar opciones requeridas
        if (string.IsNullOrWhiteSpace(_options.Server))
            throw new ArgumentException("Server es requerido", nameof(options));
        
        if (string.IsNullOrWhiteSpace(_options.Database))
            throw new ArgumentException("Database es requerido", nameof(options));

        // Configurar TokenCredential según el tipo de autenticación
        if (_options.UseManagedIdentity)
        {
            // Producción: Usar Managed Identity
            _tokenCredential = new ManagedIdentityCredential();
            _logger?.LogInformation("Configurado FabricDbContextFactory con Managed Identity para {Database}", _options.Database);
        }
        else
        {
            // Desarrollo local: Si hay ClientSecret, usar Service Principal; si no, usar DefaultAzureCredential (Azure CLI)
            if (!string.IsNullOrWhiteSpace(_options.ClientSecret))
            {
                // Service Principal con ClientSecret
                if (string.IsNullOrWhiteSpace(_options.TenantId))
                    throw new ArgumentException("TenantId es requerido cuando se usa Service Principal", nameof(options));
                
                if (string.IsNullOrWhiteSpace(_options.ClientId))
                    throw new ArgumentException("ClientId es requerido cuando se usa Service Principal", nameof(options));

                _tokenCredential = new ClientSecretCredential(
                    _options.TenantId,
                    _options.ClientId,
                    _options.ClientSecret);
                _logger?.LogInformation("Configurado FabricDbContextFactory con Service Principal para {Database}", _options.Database);
            }
            else
            {
                // DefaultAzureCredential: Intenta Azure CLI, Visual Studio, etc. (desarrollo local)
                _tokenCredential = new DefaultAzureCredential(new DefaultAzureCredentialOptions
                {
                    ExcludeInteractiveBrowserCredential = true
                });
                _logger?.LogInformation("Configurado FabricDbContextFactory con DefaultAzureCredential (Azure CLI) para {Database}", _options.Database);
            }
        }

        // Construir connection string base
        _connectionString = _options.BuildConnectionString();
    }

    /// <inheritdoc/>
    public TContext CreateDbContext()
    {
        if (_tokenCredential == null)
            throw new InvalidOperationException("TokenCredential no está configurado");

        try
        {
            _logger?.LogDebug("Obteniendo token de Azure AD para DbContext (síncrono)");

            // Obtener token de Azure AD con el scope correcto para Fabric/SQL
            // IMPORTANTE: El scope debe ser "https://database.windows.net/.default" (con punto antes de default)
            var tokenRequestContext = new TokenRequestContext(new[] { "https://database.windows.net/.default" });
            var token = _tokenCredential.GetToken(tokenRequestContext, CancellationToken.None);

            _logger?.LogDebug("Token obtenido exitosamente. Creando DbContext...");

            // Crear conexión con token
            var connection = new SqlConnection(_connectionString)
            {
                AccessToken = token.Token
            };

            // Configurar DbContextOptions usando la conexión
            var optionsBuilder = new DbContextOptionsBuilder<TContext>()
                .UseSqlServer(
                    connection,
                    sqlOptions => sqlOptions.CommandTimeout(_options.CommandTimeout))
                .EnableSensitiveDataLogging(false);

            var context = _contextFactory(optionsBuilder.Options);

            _logger?.LogDebug("DbContext creado exitosamente");
            return context;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error al crear DbContext: {Mensaje}", ex.Message);
            throw new InvalidOperationException($"Error al crear DbContext para Microsoft Fabric: {ex.Message}", ex);
        }
    }

    /// <inheritdoc/>
    public async Task<TContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
    {
        if (_tokenCredential == null)
            throw new InvalidOperationException("TokenCredential no está configurado");

        try
        {
            _logger?.LogDebug("Obteniendo token de Azure AD para DbContext (async)");

            // Obtener token de Azure AD con el scope correcto para Fabric/SQL
            // IMPORTANTE: El scope debe ser "https://database.windows.net/.default" (con punto antes de default)
            var tokenRequestContext = new TokenRequestContext(new[] { "https://database.windows.net/.default" });
            var token = await _tokenCredential.GetTokenAsync(tokenRequestContext, cancellationToken);

            _logger?.LogDebug("Token obtenido exitosamente. Creando DbContext...");

            // Crear conexión con token
            var connection = new SqlConnection(_connectionString)
            {
                AccessToken = token.Token
            };

            // Configurar DbContextOptions usando la conexión
            var optionsBuilder = new DbContextOptionsBuilder<TContext>()
                .UseSqlServer(
                    connection,
                    sqlOptions => sqlOptions.CommandTimeout(_options.CommandTimeout))
                .EnableSensitiveDataLogging(false);

            var context = _contextFactory(optionsBuilder.Options);

            _logger?.LogDebug("DbContext creado exitosamente");
            return context;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error al crear DbContext: {Mensaje}", ex.Message);
            throw new InvalidOperationException($"Error al crear DbContext para Microsoft Fabric: {ex.Message}", ex);
        }
    }
}

