namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener el control de calidad de un cliente desde CustomerSupport API (vía Conexión Externa gRPC)
/// </summary>
public interface IServicioControlCalidadCustomerSupport
{
    /// <summary>
    /// Obtiene los registros de control de calidad de un cliente desde CustomerSupport API
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de registros de control de calidad o lista vacía si no hay datos o hay error</returns>
    Task<List<ControlCalidadExternoDto>> ObtenerControlCalidadAsync(
        string idCliente,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO que representa un registro de control de calidad obtenido de CustomerSupport API
/// </summary>
public record ControlCalidadExternoDto
{
    /// <summary>
    /// Título
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// ID de la compañía
    /// </summary>
    public int CompanyId { get; init; }

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// ID del plan
    /// </summary>
    public int PlanId { get; init; }

    /// <summary>
    /// Nombre del plan
    /// </summary>
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Operador
    /// </summary>
    public string Operador { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de entrada (formato ISO 8601)
    /// </summary>
    public string EntryDate { get; init; } = string.Empty;

    /// <summary>
    /// Observación
    /// </summary>
    public string Observacion { get; init; } = string.Empty;

    /// <summary>
    /// Lista de manejos (handlings)
    /// </summary>
    public List<ControlCalidadHandlingExternoDto> Handlings { get; init; } = new();

    /// <summary>
    /// Lista de detalles
    /// </summary>
    public List<ControlCalidadDetailExternoDto> Detail { get; init; } = new();

    /// <summary>
    /// Lista de encuestas
    /// </summary>
    public List<ControlCalidadSurveyExternoDto> Survey { get; init; } = new();
}

/// <summary>
/// DTO de manejo (handling) dentro de control de calidad
/// </summary>
public record ControlCalidadHandlingExternoDto
{
    /// <summary>
    /// Fecha del manejo (formato ISO 8601)
    /// </summary>
    public string HandlingDate { get; init; } = string.Empty;

    /// <summary>
    /// Operador
    /// </summary>
    public string Operador { get; init; } = string.Empty;

    /// <summary>
    /// Observación
    /// </summary>
    public string Observacion { get; init; } = string.Empty;

    /// <summary>
    /// Teléfono
    /// </summary>
    public string Phone { get; init; } = string.Empty;
}

/// <summary>
/// DTO de detalle dentro de control de calidad
/// </summary>
public record ControlCalidadDetailExternoDto
{
    /// <summary>
    /// ID de la compañía
    /// </summary>
    public int CompanyId { get; init; }

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// ID del plan
    /// </summary>
    public int PlanId { get; init; }

    /// <summary>
    /// Nombre del plan
    /// </summary>
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de cita (formato ISO 8601)
    /// </summary>
    public string AppointmentDate { get; init; } = string.Empty;

    /// <summary>
    /// Paciente
    /// </summary>
    public string Patient { get; init; } = string.Empty;

    /// <summary>
    /// Parentesco
    /// </summary>
    public string Relationship { get; init; } = string.Empty;

    /// <summary>
    /// Tipo de especialidad
    /// </summary>
    public string SpecialtyType { get; init; } = string.Empty;

    /// <summary>
    /// Especialidad
    /// </summary>
    public string Specialty { get; init; } = string.Empty;

    /// <summary>
    /// Ciudad
    /// </summary>
    public string Ciudad { get; init; } = string.Empty;

    /// <summary>
    /// Clínica
    /// </summary>
    public string Clinic { get; init; } = string.Empty;

    /// <summary>
    /// Doctor
    /// </summary>
    public string Doctor { get; init; } = string.Empty;

    /// <summary>
    /// Observación
    /// </summary>
    public string Observacion { get; init; } = string.Empty;
}

/// <summary>
/// DTO de encuesta dentro de control de calidad
/// </summary>
public record ControlCalidadSurveyExternoDto
{
    /// <summary>
    /// Título
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// ID de la compañía
    /// </summary>
    public int CompanyId { get; init; }

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// ID del plan
    /// </summary>
    public int PlanId { get; init; }

    /// <summary>
    /// Nombre del plan
    /// </summary>
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Identificación
    /// </summary>
    public string Identification { get; init; } = string.Empty;

    /// <summary>
    /// Nombre completo
    /// </summary>
    public string FullName { get; init; } = string.Empty;

    /// <summary>
    /// Teléfono
    /// </summary>
    public string Phone { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de encuesta (formato ISO 8601)
    /// </summary>
    public string SurveyDate { get; init; } = string.Empty;

    /// <summary>
    /// Preguntas y respuestas
    /// </summary>
    public List<ControlCalidadQuestionExternoDto> Questions { get; init; } = new();
}

/// <summary>
/// DTO de pregunta/respuesta en encuesta de control de calidad
/// </summary>
public record ControlCalidadQuestionExternoDto
{
    /// <summary>
    /// Pregunta
    /// </summary>
    public string Question { get; init; } = string.Empty;

    /// <summary>
    /// Respuesta
    /// </summary>
    public string Answer { get; init; } = string.Empty;
}
