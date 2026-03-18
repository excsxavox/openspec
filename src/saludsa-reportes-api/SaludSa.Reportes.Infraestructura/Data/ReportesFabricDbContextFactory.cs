using Azure.Core;
using Azure.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Reportes.Infraestructura.Interceptors;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

namespace Reportes.Infraestructura.Data;

/// <summary>
/// Fábrica de ReportesDbContext que añade el interceptor para consultas cross-database
/// a LAKEHOUSE_NEXSA (sl_asb_cliente_plan_producto).
/// </summary>
public class ReportesFabricDbContextFactory : IFabricDbContextFactory<ReportesDbContext>
{
    private static readonly string[] SqlDatabaseScope = ["https://database.windows.net/.default"];

    private readonly FabricConnectionOptions _options;
    private readonly TokenCredential? _tokenCredential;
    private readonly CrossDatabaseTableInterceptor _interceptor;
    private readonly string _connectionString;
    private readonly ILogger<ReportesFabricDbContextFactory>? _logger;

    /// <summary>
    /// Crea una instancia de la fábrica.
    /// </summary>
    public ReportesFabricDbContextFactory(
        FabricConnectionOptions options,
        ILogger<ReportesFabricDbContextFactory>? logger = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger;

        if (string.IsNullOrWhiteSpace(_options.Server))
            throw new ArgumentException("Server es requerido", nameof(options));

        if (string.IsNullOrWhiteSpace(_options.Database))
            throw new ArgumentException("Database es requerido", nameof(options));

        _interceptor = new CrossDatabaseTableInterceptor(
            _options.DatabaseLakehouseNexsa ?? "LAKEHOUSE_NEXSA");

        if (_options.UseManagedIdentity)
        {
            _tokenCredential = new ManagedIdentityCredential();
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(_options.ClientSecret))
            {
                if (string.IsNullOrWhiteSpace(_options.TenantId))
                    throw new ArgumentException("TenantId es requerido cuando se usa Service Principal", nameof(options));
                if (string.IsNullOrWhiteSpace(_options.ClientId))
                    throw new ArgumentException("ClientId es requerido cuando se usa Service Principal", nameof(options));

                _tokenCredential = new ClientSecretCredential(
                    _options.TenantId,
                    _options.ClientId,
                    _options.ClientSecret);
            }
            else
            {
                _tokenCredential = new DefaultAzureCredential(new DefaultAzureCredentialOptions
                {
                    ExcludeInteractiveBrowserCredential = true
                });
            }
        }

        _connectionString = _options.BuildConnectionString();
    }

    /// <inheritdoc/>
    public ReportesDbContext CreateDbContext()
    {
        if (_tokenCredential == null)
            throw new InvalidOperationException("TokenCredential no está configurado");

        try
        {
            var tokenRequestContext = new TokenRequestContext(SqlDatabaseScope);
            var token = _tokenCredential.GetToken(tokenRequestContext, CancellationToken.None);

            var connection = new SqlConnection(_connectionString)
            {
                AccessToken = token.Token
            };

            var optionsBuilder = new DbContextOptionsBuilder<ReportesDbContext>()
                .UseSqlServer(
                    connection,
                    sqlOptions => sqlOptions.CommandTimeout(_options.CommandTimeout))
                .AddInterceptors(_interceptor)
                .EnableSensitiveDataLogging(false);

            return new ReportesDbContext(optionsBuilder.Options);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger != null && _logger.IsEnabled(LogLevel.Error))
                _logger.LogError(ex, "Error al crear ReportesDbContext: {Mensaje}", mensaje);
            throw new InvalidOperationException($"Error al crear ReportesDbContext para Microsoft Fabric: {mensaje}", ex);
        }
    }

    /// <inheritdoc/>
    public async Task<ReportesDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
    {
        if (_tokenCredential == null)
            throw new InvalidOperationException("TokenCredential no está configurado");

        try
        {
            var tokenRequestContext = new TokenRequestContext(SqlDatabaseScope);
            var token = await _tokenCredential.GetTokenAsync(tokenRequestContext, cancellationToken);

            var connection = new SqlConnection(_connectionString)
            {
                AccessToken = token.Token
            };

            var optionsBuilder = new DbContextOptionsBuilder<ReportesDbContext>()
                .UseSqlServer(
                    connection,
                    sqlOptions => sqlOptions.CommandTimeout(_options.CommandTimeout))
                .AddInterceptors(_interceptor)
                .EnableSensitiveDataLogging(false);

            return new ReportesDbContext(optionsBuilder.Options);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger != null && _logger.IsEnabled(LogLevel.Error))
                _logger.LogError(ex, "Error al crear ReportesDbContext: {Mensaje}", mensaje);
            throw new InvalidOperationException($"Error al crear ReportesDbContext para Microsoft Fabric: {mensaje}", ex);
        }
    }
}
