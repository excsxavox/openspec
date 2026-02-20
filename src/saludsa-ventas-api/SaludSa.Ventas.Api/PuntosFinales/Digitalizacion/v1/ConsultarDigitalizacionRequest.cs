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
    /// Filtro opcional por estados de la venta (lista: uno o varios).
    /// </summary>
    IEnumerable<string>? Estados = null,

    /// <summary>
    /// Filtro opcional por grupo de producto (ID numérico).
    /// </summary>
    int? GrupoProducto = null,

    /// <summary>
    /// Filtro opcional por grupo de producto como CodigoAffinity o GUID.
    /// Si se proporciona, se resuelve vía catálogo al IdGrupoProducto.
    /// Tiene prioridad sobre GrupoProducto cuando ambos están presentes.
    /// </summary>
    string? GrupoProductoCodigoAffinity = null,

    /// <summary>
    /// Filtro opcional por producto (ID numérico).
    /// </summary>
    int? Producto = null,

    /// <summary>
    /// Filtro opcional por producto como CodigoAffinity o GUID.
    /// Se resuelve vía catálogo al IdProducto.
    /// </summary>
    string? ProductoCodigoAffinity = null,

    /// <summary>
    /// Filtro opcional por plan (ID numérico).
    /// </summary>
    int? Plan = null,

    /// <summary>
    /// Filtro opcional por plan como CodigoAffinity o GUID.
    /// Se resuelve vía catálogo al IdPlan.
    /// </summary>
    string? PlanCodigoAffinity = null,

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
    /// Atrapa cualquier campo adicional enviado en el JSON del request (Filtros Dinámicos).
    /// Claves soportadas: region, zona, agencia, sucursal, lugar (zonificación), grupoProducto, producto, plan (productos).
    /// Valores: GUID como string o número IdAffinity/CodigoAffinity.
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? FiltrosDinamicos { get; set; }
}
