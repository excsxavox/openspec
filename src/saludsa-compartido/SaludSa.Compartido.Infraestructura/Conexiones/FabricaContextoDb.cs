using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Azure.Identity;
using Microsoft.Data.SqlClient;
using Azure.Core;

namespace SaludSa.Compartido.Infraestructura.Conexiones;

/// <summary>
/// Implementación de factory para DbContext con soporte para Azure SQL y Managed Identity
/// </summary>
public class FabricaContextoDb<TContext> : IFabricaContextoDb<TContext> where TContext : DbContext
{
    private readonly OpcionesConexionSql _opciones;
    private readonly ILogger<FabricaContextoDb<TContext>> _logger;
    private readonly Func<DbContextOptions<TContext>, TContext> _factoriaContexto;
    private readonly TokenCredential? _credencialToken;

    public FabricaContextoDb(
        OpcionesConexionSql opciones,
        Func<DbContextOptions<TContext>, TContext> factoriaContexto,
        ILogger<FabricaContextoDb<TContext>> logger)
    {
        _opciones = opciones ?? throw new ArgumentNullException(nameof(opciones));
        _factoriaContexto = factoriaContexto ?? throw new ArgumentNullException(nameof(factoriaContexto));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        if (string.IsNullOrWhiteSpace(_opciones.CadenaConexion))
            throw new ArgumentException("La cadena de conexión es requerida", nameof(opciones));

        // Configurar credencial de Azure si se usa Managed Identity
        if (_opciones.UsarManagedIdentity)
        {
            _credencialToken = new DefaultAzureCredential();
            _logger.LogInformation("Factory de contexto configurada con Managed Identity de Azure");
        }
        else
        {
            _logger.LogInformation("Factory de contexto configurada con autenticación estándar");
        }
    }

    public TContext CrearContexto()
    {
        var constructor = new DbContextOptionsBuilder<TContext>();
        ConfigurarOpciones(constructor);
        return _factoriaContexto(constructor.Options);
    }

    public async Task<TContext> CrearContextoAsync(CancellationToken cancellationToken = default)
    {
        var constructor = new DbContextOptionsBuilder<TContext>();
        await ConfigurarOpcionesAsync(constructor, cancellationToken);
        return _factoriaContexto(constructor.Options);
    }

    private void ConfigurarOpciones(DbContextOptionsBuilder<TContext> constructor)
    {
        if (_opciones.UsarManagedIdentity && _credencialToken != null)
        {
            // Obtener token de acceso
            var contextoSolicitudToken = new TokenRequestContext(new[] { "https://database.windows.net//.default" });
            var token = _credencialToken.GetToken(contextoSolicitudToken, CancellationToken.None);

            // Crear conexión con token
            var conexion = new SqlConnection(_opciones.CadenaConexion)
            {
                AccessToken = token.Token
            };

            constructor.UseSqlServer(conexion, opciones =>
            {
                opciones.CommandTimeout(_opciones.TimeoutComando);
                opciones.EnableRetryOnFailure(_opciones.MaximoReintentos);
            });
        }
        else
        {
            constructor.UseSqlServer(_opciones.CadenaConexion, opciones =>
            {
                opciones.CommandTimeout(_opciones.TimeoutComando);
                opciones.EnableRetryOnFailure(_opciones.MaximoReintentos);
            });
        }

        // Configuración adicional
        constructor.EnableSensitiveDataLogging(false);
        constructor.EnableDetailedErrors(true);
    }

    private async Task ConfigurarOpcionesAsync(DbContextOptionsBuilder<TContext> constructor, CancellationToken cancellationToken)
    {
        if (_opciones.UsarManagedIdentity && _credencialToken != null)
        {
            // Obtener token de acceso de forma asíncrona
            var contextoSolicitudToken = new TokenRequestContext(new[] { "https://database.windows.net//.default" });
            var token = await _credencialToken.GetTokenAsync(contextoSolicitudToken, cancellationToken);

            // Crear conexión con token
            var conexion = new SqlConnection(_opciones.CadenaConexion)
            {
                AccessToken = token.Token
            };

            constructor.UseSqlServer(conexion, opciones =>
            {
                opciones.CommandTimeout(_opciones.TimeoutComando);
                opciones.EnableRetryOnFailure(_opciones.MaximoReintentos);
            });
        }
        else
        {
            constructor.UseSqlServer(_opciones.CadenaConexion, opciones =>
            {
                opciones.CommandTimeout(_opciones.TimeoutComando);
                opciones.EnableRetryOnFailure(_opciones.MaximoReintentos);
            });
        }

        // Configuración adicional
        constructor.EnableSensitiveDataLogging(false);
        constructor.EnableDetailedErrors(true);
    }
}
