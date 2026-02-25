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

    /// <summary>
    /// Filtro opcional por lugar (sucursal/agencia). Si se envía, se filtra por este lugar y opcionalmente por sus hijos.
    /// </summary>
    public Guid? IdLugar { get; init; }

    /// <summary>
    /// Si es true y se envió IdLugar, solo se muestran ventas de ese lugar. Si es false, se incluyen ventas del lugar y de sus sucursales hijas.
    /// </summary>
    public bool? SoloEsteLugar { get; init; }

    /// <summary>
    /// Si es true, cuando el usuario tiene zona y zonas dependientes, solo se muestran ventas de las zonas hijas (se excluye la zona del usuario).
    /// Si es false o no se envía, se muestran ventas de su zona y de las zonas dependientes.
    /// </summary>
    public bool? SoloZonasHijas { get; init; }

    /// <summary>
    /// Si es true y se envió IdLugar, solo se muestran ventas de las sucursales/lugares hijas (se excluye el lugar indicado).
    /// Si es false o no se envía, aplica el criterio de SoloEsteLugar (este lugar solo o este lugar y sus hijos).
    /// </summary>
    public bool? SoloLugaresHijos { get; init; }
}
