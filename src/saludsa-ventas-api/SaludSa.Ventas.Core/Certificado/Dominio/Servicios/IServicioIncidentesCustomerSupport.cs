namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener incidentes de un cliente desde CustomerSupport API (vía Conexión Externa gRPC)
/// </summary>
public interface IServicioIncidentesCustomerSupport
{
    /// <summary>
    /// Obtiene los incidentes de un cliente desde CustomerSupport API
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de incidentes o lista vacía si no hay incidentes o hay error</returns>
    Task<List<IncidenteExternoDto>> ObtenerIncidentesAsync(
        string idCliente,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO que representa un incidente obtenido de CustomerSupport API
/// </summary>
public record IncidenteExternoDto
{
    /// <summary>
    /// Título del incidente
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Estado del incidente
    /// </summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de notificación (formato ISO 8601)
    /// </summary>
    public string NotificationDate { get; init; } = string.Empty;

    /// <summary>
    /// Fecha del incidente (formato ISO 8601)
    /// </summary>
    public string IncidentDate { get; init; } = string.Empty;

    /// <summary>
    /// Número de incidente (puede incluir sufijo, ej. <c>1077_1</c>)
    /// </summary>
    public string IncidentNumber { get; init; } = string.Empty;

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
    /// Observación del incidente
    /// </summary>
    public string Observation { get; init; } = string.Empty;

    /// <summary>
    /// Operador que registró el incidente
    /// </summary>
    public string Operator { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de entrada (formato ISO 8601)
    /// </summary>
    public string EntryDate { get; init; } = string.Empty;
}
