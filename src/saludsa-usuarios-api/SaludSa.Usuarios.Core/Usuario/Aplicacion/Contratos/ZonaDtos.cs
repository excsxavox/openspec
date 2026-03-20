namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

/// <summary>
/// DTO de respuesta para una zona jerárquica con estructura anidada
/// </summary>
public record JerarquiaZonaDto(
    Guid IdZona,
    Guid IdCompania,
    Guid? IdZonaPadre,
    string TipoZona,
    string NombreZona,
    string RutaZona,
    int Nivel,
    bool Activo,
    int? IdAffinity,
    List<JerarquiaZonaDto>? Hijos
);

/// <summary>
/// DTO de respuesta para la lista de zonas jerárquicas
/// </summary>
public record JerarquiaZonasRespuesta(
    Guid IdCompania,
    List<JerarquiaZonaDto> Zonas
);

/// <summary>
/// DTO de respuesta para un lugar jerárquico con estructura anidada
/// </summary>
public record JerarquiaLugarDto(
    Guid IdLugar,
    Guid IdCompania,
    Guid IdZona,
    Guid? IdLugarPadre,
    string CodigoLugar,
    string NombreLugar,
    bool Activo,
    int? IdAffinity,
    List<JerarquiaLugarDto>? Hijos
);

/// <summary>
/// DTO de respuesta para la lista de lugares jerárquicos
/// </summary>
public record JerarquiaLugaresRespuesta(
    Guid IdCompania,
    int? IdAffinity,
    List<JerarquiaLugarDto> Lugares,
    List<JerarquiaZonaDto> Zonas
);

/// <summary>
/// DTO de detalle de un lugar (sin jerarquía)
/// </summary>
public record LugarDetalleDto(
    Guid IdLugar,
    Guid IdCompania,
    Guid IdZona,
    Guid? IdLugarPadre,
    string CodigoLugar,
    string NombreLugar,
    bool Activo,
    int? IdAffinity
);

/// <summary>
/// DTO de detalle de una zona (sin jerarquía)
/// </summary>
public record ZonaDetalleDto(
    Guid IdZona,
    Guid IdCompania,
    Guid? IdZonaPadre,
    string TipoZona,
    string NombreZona,
    string RutaZona,
    int Nivel,
    bool Activo
);

/// <summary>
/// Contexto de zona del usuario para filtrar ventas por jerarquía.
/// Si EsUltimoNivel es true, el usuario solo ve sus propias ventas (filtrar por IdVendedor).
/// Si es false, ve ventas de su zona y zonas hijas (IdsZonasVisibles).
/// Si IgnorarZonificacion es true (ej. rol "Administrador de Servicios"), no se aplica filtro por zona/lugar/vendedor por zonificación.
/// IdsTenantsVentasJerarquia: IdTenant de filas en CompaniaNegocios con IdCompaniaRelacionada = tenant del usuario (ventas de negocios hijos).
/// IdsLugaresVisibles: lugares del usuario + hijos; si tiene valores, las ventas se filtran además por estos lugares.
/// </summary>
public record ContextoZonaUsuarioDto(
    Guid IdZona,
    bool EsUltimoNivel,
    IReadOnlyList<Guid> IdsZonasVisibles,
    bool IgnorarZonificacion = false,
    IReadOnlyList<Guid>? IdsLugaresVisibles = null,
    IReadOnlyList<Guid>? IdsTenantsVentasJerarquia = null
);

