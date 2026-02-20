using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Request para consultar digitalización con filtros opcionales.
/// Igual que Reportes: POST con body, soporta FiltrosDinamicos para zonificación dinámica.
/// La paginación se envía en query params (?pagina=1&amp;tamanoPagina=25).
/// </summary>
/// <remarks>
/// FiltrosDinamicos: captura campos adicionales (region, zona, agencia, sucursal, lugar).
/// - zona: IdJerarquiaZona (GUID)
/// - agencia, sucursal, lugar: IdLugar (GUID)
/// - region: requiere resolución vía jerarquía (se soporta si se envía como GUID de zona padre)
/// </remarks>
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
    /// Filtro opcional por zona (IdJerarquiaZona, GUID como string).
    /// También se puede enviar en FiltrosDinamicos.zona
    /// </summary>
    string? Zona = null,

    /// <summary>
    /// Filtro opcional por región.
    /// También se puede enviar en FiltrosDinamicos.region
    /// </summary>
    string? Region = null,

    /// <summary>
    /// Filtro opcional por lugar/agencia (IdLugar, GUID como string).
    /// También se puede enviar en FiltrosDinamicos.agencia, FiltrosDinamicos.lugar o FiltrosDinamicos.sucursal
    /// </summary>
    string? Lugar = null,

    /// <summary>
    /// Filtro opcional por fecha de venta desde (inclusive)
    /// </summary>
    DateTime? FechaDesde = null,

    /// <summary>
    /// Filtro opcional por fecha de venta hasta (inclusive)
    /// </summary>
    DateTime? FechaHasta = null)
{
    /// <summary>
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos de zonificación).
    /// Claves soportadas: region, zona, agencia, sucursal, lugar (valores: GUID como string o número IdAffinity).
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}
