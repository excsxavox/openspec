using System.Data;
using Azure.Core;
using Azure.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

/// <summary>
/// Implementación de factory para crear conexiones SqlClient a Microsoft Fabric usando Azure AD Token
/// </summary>
public class FabricSqlConnectionFactory : IFabricSqlConnectionFactory
{
    private static readonly string[] SqlDatabaseScope = new[] { "https://database.windows.net/.default" };

    private readonly FabricConnectionOptions _options;
    private readonly TokenCredential? _tokenCredential;
    private readonly string _connectionString;
    private readonly ILogger<FabricSqlConnectionFactory>? _logger;

    public FabricSqlConnectionFactory(
        FabricConnectionOptions options,
        ILogger<FabricSqlConnectionFactory>? logger = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger;
        
        // Validar opciones requeridas
        if (string.IsNullOrWhiteSpace(_options.Server))
        {
            _logger?.LogError("Server no está configurado. Valor recibido: '{Server}'", _options.Server);
            throw new ArgumentException(
                $"Server es requerido pero está vacío o null. " +
                $"Verifica que la configuración 'Fabric:Server' esté presente en appsettings.json. " +
                $"Valor actual: '{_options.Server}'", 
                nameof(options));
        }
        
        if (string.IsNullOrWhiteSpace(_options.Database))
        {
            _logger?.LogError("Database no está configurado. Valor recibido: '{Database}'", _options.Database);
            throw new ArgumentException(
                $"Database es requerido pero está vacío o null. " +
                $"Verifica que la configuración 'Fabric:Database' esté presente en appsettings.json. " +
                $"Valor actual: '{_options.Database}'", 
                nameof(options));
        }

        // Configurar TokenCredential según el tipo de autenticación
        if (_options.UseManagedIdentity)
        {
            // Producción: Usar Managed Identity
            _tokenCredential = new ManagedIdentityCredential();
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
            }
            else
            {
                // DefaultAzureCredential: Intenta Azure CLI, Visual Studio, etc. (desarrollo local)
                _tokenCredential = new DefaultAzureCredential(new DefaultAzureCredentialOptions
                {
                    ExcludeInteractiveBrowserCredential = true
                });
            }
        }

        // Construir connection string base
        _connectionString = _options.BuildConnectionString();
    }

    /// <inheritdoc/>
    public async Task<IDbConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (_tokenCredential == null)
            throw new InvalidOperationException("TokenCredential no está configurado");

        try
        {
            // Obtener token de Azure AD con el scope correcto para Fabric/SQL
            // IMPORTANTE: El scope debe ser "https://database.windows.net/.default" (con punto antes de default)
            var tokenRequestContext = new TokenRequestContext(SqlDatabaseScope);
            var token = await _tokenCredential.GetTokenAsync(tokenRequestContext, cancellationToken);

            // Crear conexión SQL
            var connection = new SqlConnection(_connectionString);
            
            // Asignar el token ANTES de abrir la conexión (según recomendación del especialista)
            connection.AccessToken = token.Token;

            await connection.OpenAsync(cancellationToken);
            
            return connection;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger != null && _logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al crear conexión SQL: {Mensaje}", mensaje);
            }
            throw new InvalidOperationException($"Error al crear conexión a Microsoft Fabric: {mensaje}", ex);
        }
    }

    /// <inheritdoc/>
    public IDbConnection CreateConnection()
    {
        if (_tokenCredential == null)
            throw new InvalidOperationException("TokenCredential no está configurado");

        try
        {
            // Obtener token de Azure AD con el scope correcto para Fabric/SQL
            // IMPORTANTE: El scope debe ser "https://database.windows.net/.default" (con punto antes de default)
            var tokenRequestContext = new TokenRequestContext(SqlDatabaseScope);
            var token = _tokenCredential.GetToken(tokenRequestContext, CancellationToken.None);

            // Crear conexión SQL
            var connection = new SqlConnection(_connectionString);
            
            // Asignar el token ANTES de abrir la conexión (según recomendación del especialista)
            connection.AccessToken = token.Token;

            connection.Open();
            
            return connection;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger != null && _logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al crear conexión SQL: {Mensaje}", mensaje);
            }
            throw new InvalidOperationException($"Error al crear conexión a Microsoft Fabric: {mensaje}", ex);
        }
    }
}

