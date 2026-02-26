namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener las citas de un cliente desde CustomerSupport API (vía Conexión Externa gRPC)
/// </summary>
public interface IServicioCitasCustomerSupport
{
    /// <summary>
    /// Obtiene las citas de un cliente desde CustomerSupport API
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de citas o lista vacía si no hay datos o hay error</returns>
    Task<List<CitaExternoDto>> ObtenerCitasAsync(
        string idCliente,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO que representa una cita obtenida de CustomerSupport API
/// </summary>
public record CitaExternoDto
{
    /// <summary>
    /// Título
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del paciente
    /// </summary>
    public string PatientName { get; init; } = string.Empty;

    /// <summary>
    /// Parentesco del paciente
    /// </summary>
    public string RelationshipPatient { get; init; } = string.Empty;

    /// <summary>
    /// ID de la compañía
    /// </summary>
    public int CompanyId { get; init; }

    /// <summary>
    /// ID del plan
    /// </summary>
    public int PlanId { get; init; }

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del plan
    /// </summary>
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de la cita (formato ISO 8601)
    /// </summary>
    public string AppointmentDate { get; init; } = string.Empty;

    /// <summary>
    /// Nombre de la especialidad
    /// </summary>
    public string SpecialtyName { get; init; } = string.Empty;

    /// <summary>
    /// Ciudad
    /// </summary>
    public string City { get; init; } = string.Empty;

    /// <summary>
    /// Clínica
    /// </summary>
    public string Clinic { get; init; } = string.Empty;

    /// <summary>
    /// Doctor
    /// </summary>
    public string Doctor { get; init; } = string.Empty;

    /// <summary>
    /// Usuario
    /// </summary>
    public string User { get; init; } = string.Empty;

    /// <summary>
    /// Fecha del evento (formato ISO 8601)
    /// </summary>
    public string EventDate { get; init; } = string.Empty;

    /// <summary>
    /// Tipo de especialidad
    /// </summary>
    public string SpecialtyType { get; init; } = string.Empty;

    /// <summary>
    /// Estado de la cita
    /// </summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del beneficio de promoción
    /// </summary>
    public string PromotionBenefitName { get; init; } = string.Empty;
}
