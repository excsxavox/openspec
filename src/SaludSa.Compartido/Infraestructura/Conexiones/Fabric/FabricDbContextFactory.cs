using Azure.Core;
using Azure.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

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

    public FabricDbContextFactory(
        FabricConnectionOptions options,
        Func<DbContextOptions<TContext>, TContext> contextFactory)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        
        // Validar opciones requeridas
        if (string.IsNullOrWhiteSpace(_options.Server))
            throw new ArgumentException("Server es requerido", nameof(options));
        
        if (string.IsNullOrWhiteSpace(_options.Database))
            throw new ArgumentException("Database es requerido", nameof(options));

        // Configurar TokenCredential según el tipo de autenticación
        if (_options.UseManagedIdentity)
        {
            _tokenCredential = new DefaultAzureCredential();
        }
        else
        {
            if (string.IsNullOrWhiteSpace(_options.TenantId))
                throw new ArgumentException("TenantId es requerido cuando no se usa Managed Identity", nameof(options));
            
            if (string.IsNullOrWhiteSpace(_options.ClientId))
                throw new ArgumentException("ClientId es requerido cuando no se usa Managed Identity", nameof(options));
            
            if (string.IsNullOrWhiteSpace(_options.ClientSecret))
                throw new ArgumentException("ClientSecret es requerido cuando no se usa Managed Identity", nameof(options));

            _tokenCredential = new ClientSecretCredential(
                _options.TenantId,
                _options.ClientId,
                _options.ClientSecret);
        }

        // Construir connection string base
        _connectionString = _options.BuildConnectionString();
    }

    /// <inheritdoc/>
    public TContext CreateDbContext()
    {
        if (_tokenCredential == null)
            throw new InvalidOperationException("TokenCredential no está configurado");

        // Obtener token de Azure AD (síncrono)
        var tokenRequestContext = new TokenRequestContext(new[] { "https://database.windows.net//.default" });
        var token = _tokenCredential.GetToken(tokenRequestContext, CancellationToken.None);

        // Crear conexión con token de acceso
        var connection = new SqlConnection(_connectionString)
        {
            AccessToken = token.Token
        };

        // Configurar DbContextOptions
        var optionsBuilder = new DbContextOptionsBuilder<TContext>()
            .UseSqlServer(
                connection,
                sqlOptions => sqlOptions.CommandTimeout(_options.CommandTimeout));

        return _contextFactory(optionsBuilder.Options);
    }

    /// <inheritdoc/>
    public async Task<TContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
    {
        if (_tokenCredential == null)
            throw new InvalidOperationException("TokenCredential no está configurado");

        // Obtener token de Azure AD
        var tokenRequestContext = new TokenRequestContext(new[] { "https://database.windows.net//.default" });
        var token = await _tokenCredential.GetTokenAsync(tokenRequestContext, cancellationToken);

        // Crear conexión con token de acceso
        var connection = new SqlConnection(_connectionString)
        {
            AccessToken = token.Token
        };

        // Configurar DbContextOptions
        var optionsBuilder = new DbContextOptionsBuilder<TContext>()
            .UseSqlServer(
                connection,
                sqlOptions => sqlOptions.CommandTimeout(_options.CommandTimeout));

        return _contextFactory(optionsBuilder.Options);
    }
}

