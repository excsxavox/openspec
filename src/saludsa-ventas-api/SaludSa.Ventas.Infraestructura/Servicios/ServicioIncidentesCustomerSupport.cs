using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioIncidentesCustomerSupport para consultar incidentes desde CustomerSupport API
/// mediante la API de conexión externa usando gRPC
/// </summary>
public class ServicioIncidentesCustomerSupport : IServicioIncidentesCustomerSupport
{
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";

    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de incidentes CustomerSupport
    /// </summary>
    public ServicioIncidentesCustomerSupport(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los incidentes de un cliente desde CustomerSupport API mediante la API de conexión externa usando gRPC
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de incidentes del cliente o lista vacía si hay error</returns>
    public async Task<List<IncidenteExternoDto>> ObtenerIncidentesAsync(
        string idCliente,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idCliente))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar incidentes con client_id vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, "null o vacío" }
                });
            return new List<IncidenteExternoDto>();
        }

        try
        {
            var response = await _conexionExternaGrpcClient.ObtenerIncidentesCustomerSupportAsync(
                idCliente,
                cancellationToken);

            if (!response.Exito)
            {
                _loggerEventGrid.Warning(
                    "Error al obtener incidentes desde gRPC",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, idCliente },
                        { CLAVE_LOG_MENSAJE, response.Mensaje }
                    });
                return new List<IncidenteExternoDto>();
            }

            return response.Incidentes.Select(i => new IncidenteExternoDto
            {
                Title = i.Title,
                Status = i.Status,
                NotificationDate = i.NotificationDate,
                IncidentDate = i.IncidentDate,
                IncidentNumber = i.IncidentNumber,
                CompanyId = i.CompanyId,
                CompanyName = i.CompanyName,
                PlanId = i.PlanId,
                PlanName = i.PlanName,
                Observation = i.Observation,
                Operator = i.OperatorName,
                EntryDate = i.EntryDate
            }).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar incidentes desde API de conexión externa vía gRPC",
                ex);
            return new List<IncidenteExternoDto>();
        }
    }
}
