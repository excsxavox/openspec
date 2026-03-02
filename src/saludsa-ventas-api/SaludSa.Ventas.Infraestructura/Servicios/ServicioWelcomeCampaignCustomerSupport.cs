using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioWelcomeCampaignCustomerSupport para consultar gestiones de campaña de bienvenida
/// desde CustomerSupport API mediante la API de conexión externa usando gRPC
/// </summary>
public class ServicioWelcomeCampaignCustomerSupport : IServicioWelcomeCampaignCustomerSupport
{
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";

    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de campaña de bienvenida (welcomeCampaign) CustomerSupport
    /// </summary>
    public ServicioWelcomeCampaignCustomerSupport(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene las gestiones de campaña de bienvenida desde CustomerSupport API mediante la API de conexión externa usando gRPC
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de gestiones de campaña de bienvenida o lista vacía si hay error</returns>
    public async Task<List<WelcomeCampaignExternoDto>> ObtenerWelcomeCampaignAsync(
        string idCliente,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idCliente))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar welcomeCampaign con client_id vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, "null o vacío" }
                });
            return new List<WelcomeCampaignExternoDto>();
        }

        try
        {
            var response = await _conexionExternaGrpcClient.ObtenerWelcomeCampaignCustomerSupportAsync(
                idCliente,
                cancellationToken);

            if (!response.Exito)
            {
                _loggerEventGrid.Warning(
                    "Error al obtener campaña de bienvenida desde gRPC",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, idCliente },
                        { CLAVE_LOG_MENSAJE, response.Mensaje }
                    });
                return new List<WelcomeCampaignExternoDto>();
            }

            return response.Registros.Select(r => new WelcomeCampaignExternoDto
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
                "Error inesperado al consultar campaña de bienvenida desde API de conexión externa vía gRPC",
                ex);
            return new List<WelcomeCampaignExternoDto>();
        }
    }
}
