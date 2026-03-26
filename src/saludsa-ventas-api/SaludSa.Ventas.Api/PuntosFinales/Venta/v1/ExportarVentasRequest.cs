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

    /// <summary>
    /// Filtro opcional por lugar (sucursal/agencia). Alineado con ConsultarVentasRequest.
    /// </summary>
    public Guid? IdLugar { get; init; }

    /// <summary>
    /// Si es true y se envió IdLugar, solo se muestran ventas de ese lugar.
    /// </summary>
    public bool? SoloEsteLugar { get; init; }

    /// <summary>
    /// Si es true, solo se muestran ventas de las zonas hijas (excluye la zona del usuario).
    /// </summary>
    public bool? SoloZonasHijas { get; init; }

    /// <summary>
    /// Si es true y se envió IdLugar, solo se muestran ventas de las sucursales hijas (excluye el lugar indicado).
    /// </summary>
    public bool? SoloLugaresHijos { get; init; }
}
