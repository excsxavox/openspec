namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener las gestiones de campaña de bienvenida (welcomeCampaign) desde CustomerSupport API (vía Conexión Externa gRPC)
/// </summary>
public interface IServicioWelcomeCampaignCustomerSupport
{
    /// <summary>
    /// Obtiene las gestiones de campaña de bienvenida de un cliente desde CustomerSupport API
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de gestiones de campaña de bienvenida o lista vacía si no hay datos o hay error</returns>
    Task<List<WelcomeCampaignExternoDto>> ObtenerWelcomeCampaignAsync(
        string idCliente,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO que representa una gestión de campaña de bienvenida obtenida de CustomerSupport API
/// </summary>
public record WelcomeCampaignExternoDto
{
    /// <summary>
    /// Título de la gestión
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Nombre de la compañía
    /// </summary>
    public string CompanyName { get; init; } = string.Empty;

    /// <summary>
    /// Nombre del plan
    /// </summary>
    public string PlanName { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de entrada (formato ISO 8601)
    /// </summary>
    public string EntryDate { get; init; } = string.Empty;

    /// <summary>
    /// Observación
    /// </summary>
    public string Observation { get; init; } = string.Empty;

    /// <summary>
    /// Operador
    /// </summary>
    public string Operator { get; init; } = string.Empty;
}
