namespace SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Parámetros de consulta para GET /buscar. Binding desde query string.
/// Agrupa los filtros para cumplir S107 (máximo 7 parámetros por método).
/// </summary>
public class ConsultarDigitalizacionParametrosQuery
{
    /// <summary>
    /// ID del tenant/sponsor (idCompania)
    /// </summary>
    public Guid? IdTenant { get; set; }

    /// <summary>
    /// Filtro por número de identificación del titular
    /// </summary>
    public string? IdentificacionTitular { get; set; }

    /// <summary>
    /// Lugar(es) para filtrar por zonificación (IdLugar como GUID). Uno o varios: lugar=guid1&amp;lugar=guid2.
    /// Con idTenant se llama gRPC Usuarios y se filtra por IdVendedor IN (usuarios de esos lugares).
    /// </summary>
    public string[]? Lugar { get; set; }

    /// <summary>
    /// Filtro por asesor(es): IdVendedor como GUID. Uno o varios: asesor=guid1&amp;asesor=guid2 (WHERE IdVendedor IN).
    /// </summary>
    public string[]? Asesor { get; set; }

    /// <summary>
    /// Documentos: DIGITALIZADOS = solo ventas con documento con NumeroCertificado; Pendiente o null = no filtro
    /// </summary>
    public string? Documentos { get; set; }

    /// <summary>
    /// Estados de la venta (array: estados=Activo&amp;estados=Anulado). Uno o varios.
    /// </summary>
    public string[]? Estados { get; set; }

    /// <summary>
    /// Lista de grupos de producto (gruposProducto=1&amp;gruposProducto=10)
    /// </summary>
    public string[]? GruposProducto { get; set; }

    /// <summary>
    /// Lista de productos (productos=1&amp;productos=2)
    /// </summary>
    public string[]? Productos { get; set; }

    /// <summary>
    /// Lista de planes (planes=1&amp;planes=2)
    /// </summary>
    public string[]? Planes { get; set; }

    /// <summary>
    /// Fecha de venta desde (inclusive)
    /// </summary>
    public DateTime? FechaDesde { get; set; }

    /// <summary>
    /// Fecha de venta hasta (inclusive)
    /// </summary>
    public DateTime? FechaHasta { get; set; }

    /// <summary>
    /// Número de página
    /// </summary>
    public int? Pagina { get; set; }

    /// <summary>
    /// Tamaño de página
    /// </summary>
    public int? TamanoPagina { get; set; }
}
