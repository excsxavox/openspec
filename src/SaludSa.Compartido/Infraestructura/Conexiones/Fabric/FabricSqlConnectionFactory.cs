using System.Data;
using Azure.Core;
using Azure.Identity;
using Microsoft.Data.SqlClient;

namespace SaludSa.Compartido.Infraestructura.Conexiones.Fabric;

/// <summary>
/// Implementación de factory para crear conexiones SqlClient a Microsoft Fabric usando Azure AD Token
/// </summary>
public class FabricSqlConnectionFactory : IFabricSqlConnectionFactory
{
    private readonly FabricConnectionOptions _options;
    private readonly TokenCredential? _tokenCredential;
    private readonly string _connectionString;

    public FabricSqlConnectionFactory(FabricConnectionOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        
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
    public async Task<IDbConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (_tokenCredential == null)
            throw new InvalidOperationException("TokenCredential no está configurado");

        // Obtener token de Azure AD
        var tokenRequestContext = new TokenRequestContext(new[] { "https://database.windows.net//.default" });
        var token = await _tokenCredential.GetTokenAsync(tokenRequestContext, cancellationToken);

        // Crear conexión con el token
        var connection = new SqlConnection(_connectionString);
        connection.AccessToken = token.Token;

        await connection.OpenAsync(cancellationToken);
        
        return connection;
    }

    /// <inheritdoc/>
    public IDbConnection CreateConnection()
    {
        if (_tokenCredential == null)
            throw new InvalidOperationException("TokenCredential no está configurado");

        // Obtener token de Azure AD (síncrono)
        var tokenRequestContext = new TokenRequestContext(new[] { "https://database.windows.net//.default" });
        var token = _tokenCredential.GetToken(tokenRequestContext, CancellationToken.None);

        // Crear conexión con el token
        var connection = new SqlConnection(_connectionString);
        connection.AccessToken = token.Token;

        connection.Open();
        
        return connection;
    }
}

