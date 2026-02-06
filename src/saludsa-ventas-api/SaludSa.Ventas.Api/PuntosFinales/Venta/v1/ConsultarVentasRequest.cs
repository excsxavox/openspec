namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Request para consultar ventas con filtros opcionales y paginación
/// </summary>
public record ConsultarVentasRequest
{
    /// <summary>
    /// Filtro opcional por estado de la venta
    /// </summary>
    public string? IdCatEstado { get; init; }

    /// <summary>
    /// Filtro opcional por fecha de venta desde (inclusive)
    /// </summary>
    public DateTime? FechaVentaDesde { get; init; }

    /// <summary>
    /// Filtro opcional por fecha de venta hasta (inclusive)
    /// </summary>
    public DateTime? FechaVentaHasta { get; init; }

    /// <summary>
    /// Filtro opcional por número de identificación del cliente (búsqueda parcial)
    /// </summary>
    public string? NumeroIdentificacion { get; init; }

    /// <summary>
    /// Filtro opcional por nombre del cliente (búsqueda parcial)
    /// </summary>
    public string? NombreCliente { get; init; }

    /// <summary>
    /// Número de página para paginación (opcional)
    /// </summary>
    public int? Pagina { get; init; }

    /// <summary>
    /// Tamaño de página para paginación (opcional)
    /// </summary>
    public int? TamanoPagina { get; init; }
}
