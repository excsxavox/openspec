using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioPagosInstalmentos para consultar pagos e instalmentos desde Affinity API
/// mediante la API de conexión externa usando gRPC
/// </summary>
public class ServicioPagosInstalmentos : IServicioPagosInstalmentos
{
    private const string CLAVE_LOG_ID_CONTRATO = "IdContrato";

    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de pagos e instalmentos
    /// </summary>
    public ServicioPagosInstalmentos(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los pagos e instalmentos de un contrato desde Affinity API mediante la API de conexión externa usando gRPC
    /// </summary>
    public async Task<PagosInstalmentosExternoDto?> ObtenerPagosInstalmentosAsync(
        string idContrato,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idContrato))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar pagos con ID de contrato vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, "null o vacío" }
                });
            return null;
        }

        try
        {
            var pagos = await _conexionExternaGrpcClient.ObtenerPagosInstalmentosAsync(
                idContrato,
                cancellationToken);

            return pagos;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar pagos desde API de conexión externa vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO, idContrato }
                });
            return null;
        }
    }
}
