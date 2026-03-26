namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

/// <summary>
/// Contrato de entrada para el caso de uso de consulta de ventas de digitalización.
/// La capa API (controlador) mapea query/body HTTP a esta solicitud; el caso de uso solo recibe datos ya normalizados.
/// Incluye filtros por sponsor, identificación del titular, estados, productos/planes, zonificación y rango de fechas.
/// </summary>
/// <param name="Sponsor">Filtro opcional por sponsor (idCompania como string)</param>
/// <param name="IdentificacionTitular">Filtro opcional por número de identificación del titular (busca intervinientes y clientes)</param>
/// <param name="Estados">Filtro opcional por códigos de estado de la venta (WHERE IN EstadoAffinity; null = no filtro)</param>
/// <param name="Documentos">null/vacío = ventas con al menos un certificado; Pendiente = pendientes de digitalizar; DIGITALIZADOS = con al menos un doc digitalizado</param>
/// <param name="GruposProducto">Filtro opcional por grupos de producto (códigos Affinity o GUIDs de catálogo)</param>
/// <param name="Productos">Filtro opcional por productos (códigos Affinity o GUIDs)</param>
/// <param name="Planes">Filtro opcional por planes (códigos Affinity o GUIDs)</param>
/// <param name="Lugar">Filtro opcional por lugar/agencia (IdLugar como string/GUID; un solo valor)</param>
/// <param name="Lugares">Filtro opcional por lista de lugares (IdLugar como string/GUID); se usa con idTenant para filtrar por IdVendedor vía gRPC usuarios</param>
/// <param name="Asesor">Filtro opcional por asesor(es): IdVendedor como string/GUID; uno o varios (WHERE IdVendedor IN)</param>
/// <param name="FechaDesde">Filtro opcional por fecha de venta desde (inclusive)</param>
/// <param name="FechaHasta">Filtro opcional por fecha de venta hasta (inclusive)</param>
public record ConsultarDigitalizacionSolicitud(
    string? Sponsor = null,
    string? IdentificacionTitular = null,
    IEnumerable<string>? Estados = null,
    string? Documentos = null,
    IEnumerable<string>? GruposProducto = null,
    IEnumerable<string>? Productos = null,
    IEnumerable<string>? Planes = null,
    string? Lugar = null,
    IEnumerable<string>? Lugares = null,
    IEnumerable<string>? Asesor = null,
    DateTime? FechaDesde = null,
    DateTime? FechaHasta = null);
