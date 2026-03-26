namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener las gestiones de atención al cliente (customerService) desde CustomerSupport API (vía Conexión Externa gRPC)
/// </summary>
public interface IServicioCustomerServiceCustomerSupport
{
    /// <summary>
    /// Obtiene las gestiones de atención al cliente de un cliente desde CustomerSupport API
    /// </summary>
    /// <param name="idCliente">ID del cliente (client_id en CustomerSupport)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de gestiones de atención al cliente o lista vacía si no hay datos o hay error</returns>
    Task<List<CustomerServiceExternoDto>> ObtenerCustomerServiceAsync(
        string idCliente,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO que representa una gestión de atención al cliente obtenida de CustomerSupport API
/// </summary>
public record CustomerServiceExternoDto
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
