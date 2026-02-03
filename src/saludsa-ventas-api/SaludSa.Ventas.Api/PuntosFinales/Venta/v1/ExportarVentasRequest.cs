namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Request para exportar ventas a Excel con filtros opcionales
/// </summary>
public record ExportarVentasRequest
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
    /// Filtro opcional por ID del vendedor
    /// </summary>
    public Guid? IdVendedor { get; init; }

    /// <summary>
    /// Filtro opcional por ID del cliente
    /// </summary>
    public Guid? IdCliente { get; init; }

    /// <summary>
    /// Filtro opcional por ID del plan
    /// </summary>
    public int? IdPlan { get; init; }

    /// <summary>
    /// Filtro opcional por número de identificación del cliente (búsqueda parcial)
    /// </summary>
    public string? NumeroIdentificacion { get; init; }

    /// <summary>
    /// Filtro opcional por nombre del cliente (búsqueda parcial)
    /// </summary>
    public string? NombreCliente { get; init; }
}
