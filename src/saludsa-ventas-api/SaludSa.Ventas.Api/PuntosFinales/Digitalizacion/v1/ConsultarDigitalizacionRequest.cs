using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Request para consultar digitalización con filtros opcionales.
/// Igual que Reportes: POST con body, soporta FiltrosDinamicos para zonificación dinámica.
/// La paginación se envía en query params (?pagina=1&amp;tamanoPagina=25).
/// </summary>
/// <remarks>
/// FiltrosDinamicos: captura campos adicionales (agencia, sucursal, lugar; opcionalmente zona/region en body).
/// - agencia, sucursal, lugar: IdLugar (GUID)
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
    /// Filtro opcional por lista de grupos de producto (IDs, CodigoAffinity o GUID).
    /// Siempre lista desde el front.
    /// </summary>
    IEnumerable<string>? GruposProducto = null,

    /// <summary>
    /// Filtro opcional por lista de productos (IDs, CodigoAffinity o GUID).
    /// Siempre lista desde el front.
    /// </summary>
    IEnumerable<string>? Productos = null,

    /// <summary>
    /// Filtro opcional por lista de planes (IDs, CodigoAffinity o GUID).
    /// Siempre lista desde el front.
    /// </summary>
    IEnumerable<string>? Planes = null,

    /// <summary>
    /// Filtro opcional por lugar/agencia (IdLugar, GUID como string; un solo valor).
    /// También se puede enviar en FiltrosDinamicos.agencia, FiltrosDinamicos.lugar o FiltrosDinamicos.sucursal
    /// </summary>
    string? Lugar = null,

    /// <summary>
    /// Filtro opcional por lista de lugares (IdLugar como GUID). Con idTenant se filtra por IdVendedor vía gRPC Usuarios.
    /// </summary>
    IEnumerable<string>? Lugares = null,

    /// <summary>
    /// Filtro opcional por asesor(es): IdVendedor como string/GUID; uno o varios (WHERE IdVendedor IN).
    /// </summary>
    IEnumerable<string>? Asesor = null,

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
