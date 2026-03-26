using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioCustomerServiceCustomerSupport para consultar gestiones de atención al cliente
/// desde CustomerSupport API mediante la API de conexión externa usando gRPC
/// </summary>
public class ServicioCustomerServiceCustomerSupport : IServicioCustomerServiceCustomerSupport
{
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";

    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de atención al cliente (customerService) CustomerSupport
    /// </summary>
    public ServicioCustomerServiceCustomerSupport(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene las gestiones de atención al cliente desde CustomerSupport API mediante la API de conexión externa usando gRPC
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de gestiones de atención al cliente o lista vacía si hay error</returns>
    public async Task<List<CustomerServiceExternoDto>> ObtenerCustomerServiceAsync(
        string idCliente,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idCliente))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar customerService con client_id vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, "null o vacío" }
                });
            return new List<CustomerServiceExternoDto>();
        }

        try
        {
            var response = await _conexionExternaGrpcClient.ObtenerCustomerServiceCustomerSupportAsync(
                idCliente,
                cancellationToken);

            if (!response.Exito)
            {
                _loggerEventGrid.Warning(
                    "Error al obtener atención al cliente desde gRPC",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, idCliente },
                        { CLAVE_LOG_MENSAJE, response.Mensaje }
                    });
                return new List<CustomerServiceExternoDto>();
            }

            return response.Registros.Select(r => new CustomerServiceExternoDto
            {
                Title = r.Title,
                CompanyName = r.CompanyName,
                PlanName = r.PlanName,
                EntryDate = r.EntryDate,
                Observation = r.Observation,
                Operator = r.OperatorName
            }).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar atención al cliente desde API de conexión externa vía gRPC",
                ex);
            return new List<CustomerServiceExternoDto>();
        }
    }
}
