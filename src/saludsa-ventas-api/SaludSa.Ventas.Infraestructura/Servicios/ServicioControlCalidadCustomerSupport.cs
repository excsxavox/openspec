using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioControlCalidadCustomerSupport para consultar control de calidad desde CustomerSupport API
/// mediante la API de conexión externa usando gRPC
/// </summary>
public class ServicioControlCalidadCustomerSupport : IServicioControlCalidadCustomerSupport
{
    private const string CLAVE_LOG_CLIENT_ID = "ClientId";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";

    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de control de calidad CustomerSupport
    /// </summary>
    public ServicioControlCalidadCustomerSupport(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los registros de control de calidad de un cliente desde CustomerSupport API mediante la API de conexión externa usando gRPC
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de registros de control de calidad del cliente o lista vacía si hay error</returns>
    public async Task<List<ControlCalidadExternoDto>> ObtenerControlCalidadAsync(
        string idCliente,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idCliente))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar control de calidad con client_id vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_CLIENT_ID, "null o vacío" }
                });
            return new List<ControlCalidadExternoDto>();
        }

        try
        {
            var response = await _conexionExternaGrpcClient.ObtenerControlCalidadCustomerSupportAsync(
                idCliente,
                cancellationToken);

            if (!response.Exito)
            {
                _loggerEventGrid.Warning(
                    "Error al obtener control de calidad desde gRPC",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_CLIENT_ID, idCliente },
                        { CLAVE_LOG_MENSAJE, response.Mensaje }
                    });
                return new List<ControlCalidadExternoDto>();
            }

            return response.Registros.Select(r => new ControlCalidadExternoDto
            {
                Title = r.Title,
                CompanyId = r.CompanyId,
                CompanyName = r.CompanyName,
                PlanId = r.PlanId,
                PlanName = r.PlanName,
                Operador = r.OperatorName,
                EntryDate = r.EntryDate,
                Observacion = r.Observation,
                Handlings = r.Handlings.Select(h => new ControlCalidadHandlingExternoDto
                {
                    HandlingDate = h.HandlingDate,
                    Operador = h.OperatorName,
                    Observacion = h.Observation,
                    Phone = h.Phone
                }).ToList(),
                Detail = r.Detail.Select(d => new ControlCalidadDetailExternoDto
                {
                    CompanyId = d.CompanyId,
                    CompanyName = d.CompanyName,
                    PlanId = d.PlanId,
                    PlanName = d.PlanName,
                    AppointmentDate = d.AppointmentDate,
                    Patient = d.Patient,
                    Relationship = d.Relationship,
                    SpecialtyType = d.SpecialtyType,
                    Specialty = d.Specialty,
                    Ciudad = d.Ciudad,
                    Clinic = d.Clinic,
                    Doctor = d.Doctor,
                    Observacion = d.Observation
                }).ToList(),
                Survey = r.Survey.Select(s => new ControlCalidadSurveyExternoDto
                {
                    Title = s.Title,
                    CompanyId = s.CompanyId,
                    CompanyName = s.CompanyName,
                    PlanId = s.PlanId,
                    PlanName = s.PlanName,
                    Identification = s.Identification,
                    FullName = s.FullName,
                    Phone = s.Phone,
                    SurveyDate = s.SurveyDate,
                    Questions = s.Questions.Select(q => new ControlCalidadQuestionExternoDto
                    {
                        Question = q.Question,
                        Answer = q.Answer
                    }).ToList()
                }).ToList()
            }).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar control de calidad desde API de conexión externa vía gRPC",
                ex);
            return new List<ControlCalidadExternoDto>();
        }
    }
}
