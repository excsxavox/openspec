namespace SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Request para consultar digitalización con filtros opcionales
/// </summary>
public record ConsultarDigitalizacionRequest(
    /// <summary>
    /// Filtro opcional por sponsor (idCompania)
    /// </summary>
    string? Sponsor = null,

    /// <summary>
    /// Filtro opcional por número de identificación del titular
    /// </summary>
    string? IdentificacionTitular = null,

    /// <summary>
    /// Filtro opcional por tipo de documento
    /// </summary>
    string? Documentos = null,

    /// <summary>
    /// Filtro opcional por estado de la venta
    /// </summary>
    string? Estado = null,

    /// <summary>
    /// Filtro opcional por grupo de producto
    /// </summary>
    int? GrupoProducto = null,

    /// <summary>
    /// Filtro opcional por producto
    /// </summary>
    int? Producto = null,

    /// <summary>
    /// Filtro opcional por plan
    /// </summary>
    int? Plan = null,

    /// <summary>
    /// Filtro opcional por zona (IdJerarquiaZona, GUID como string)
    /// </summary>
    string? Zona = null,

    /// <summary>
    /// Filtro opcional por región
    /// </summary>
    string? Region = null,

    /// <summary>
    /// Filtro opcional por fecha de venta desde (inclusive)
    /// </summary>
    DateTime? FechaDesde = null,

    /// <summary>
    /// Filtro opcional por fecha de venta hasta (inclusive)
    /// </summary>
    DateTime? FechaHasta = null,

    /// <summary>
    /// Número de página para paginación (opcional)
    /// </summary>
    int? Pagina = null,

    /// <summary>
    /// Tamaño de página para paginación (opcional)
    /// </summary>
    int? TamanoPagina = null);
