using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioDependientes para consultar dependientes desde Affinity API
/// mediante la API de conexión externa usando gRPC
/// </summary>
public class ServicioDependientes : IServicioDependientes
{
    private const string CLAVE_LOG_NUMERO_CERTIFICADO = "NumeroCertificado";

    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de dependientes
    /// </summary>
    public ServicioDependientes(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los dependientes de un contrato desde Affinity API mediante la API de conexión externa usando gRPC
    /// </summary>
    public async Task<List<DependienteExternoDto>> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroCertificado))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar dependientes con número de certificado vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, "null o vacío" }
                });
            return new List<DependienteExternoDto>();
        }

        try
        {
            var dependientes = await _conexionExternaGrpcClient.ObtenerDependientesAsync(
                numeroCertificado,
                cancellationToken);

            return dependientes;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar dependientes desde API de conexión externa vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado }
                });
            return new List<DependienteExternoDto>();
        }
    }
}
