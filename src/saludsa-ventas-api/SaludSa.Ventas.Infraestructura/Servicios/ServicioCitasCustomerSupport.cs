using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioCitasCustomerSupport para consultar citas desde CustomerSupport API
/// mediante la API de conexión externa usando gRPC
/// </summary>
public class ServicioCitasCustomerSupport : IServicioCitasCustomerSupport
{
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";

    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de citas CustomerSupport
    /// </summary>
    public ServicioCitasCustomerSupport(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene las citas de un cliente desde CustomerSupport API mediante la API de conexión externa usando gRPC
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de citas del cliente o lista vacía si hay error</returns>
    public async Task<List<CitaExternoDto>> ObtenerCitasAsync(
        string idCliente,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idCliente))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar citas con client_id vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, "null o vacío" }
                });
            return new List<CitaExternoDto>();
        }

        try
        {
            var response = await _conexionExternaGrpcClient.ObtenerCitasCustomerSupportAsync(
                idCliente,
                cancellationToken);

            if (!response.Exito)
            {
                _loggerEventGrid.Warning(
                    "Error al obtener citas desde gRPC",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, idCliente },
                        { CLAVE_LOG_MENSAJE, response.Mensaje }
                    });
                return new List<CitaExternoDto>();
            }

            return response.Citas.Select(c => new CitaExternoDto
            {
                Title = c.Title,
                PatientName = c.PatientName,
                RelationshipPatient = c.RelationshipPatient,
                CompanyId = c.CompanyId,
                PlanId = c.PlanId,
                CompanyName = c.CompanyName,
                PlanName = c.PlanName,
                AppointmentDate = c.AppointmentDate,
                SpecialtyName = c.SpecialtyName,
                City = c.City,
                Clinic = c.Clinic,
                Doctor = c.Doctor,
                User = c.User,
                EventDate = c.EventDate,
                SpecialtyType = c.SpecialtyType,
                Status = c.Status,
                PromotionBenefitName = c.PromotionBenefitName
            }).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar citas desde API de conexión externa vía gRPC",
                ex);
            return new List<CitaExternoDto>();
        }
    }
}
