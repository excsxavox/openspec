namespace SaludSa.Compartido.Grpc.Contratos;

/// <summary>
/// Respuesta con datos de lugar desde gRPC
/// </summary>
public record LugarRespuestaDto(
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
/// Respuesta con datos de zona desde gRPC
/// </summary>
public record ZonaRespuestaDto(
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
/// Usuario mínimo para respuesta de filtro por compañía y zonificación (desde gRPC Usuarios).
/// </summary>
public record UsuarioJerarquiaRespuestaDto(
    Guid IdUsuario,
    int? IdAffinity,
    string Nombres,
    string Apellidos
);

/// <summary>
/// Contexto de zona del usuario para filtrar ventas por jerarquía (desde gRPC Usuarios).
/// Si EsUltimoNivel es true, el usuario solo ve sus ventas (filtrar por IdVendedor).
/// Si es false, ve ventas de IdsZonasVisibles (su zona y zonas hijas).
/// Si IgnorarZonificacion es true (ej. rol "Administrador de Servicios"), no se aplica filtro por zona/lugar/vendedor por zonificación.
/// IdsTenantsVentasJerarquia: IdTenant hijos en CompaniaNegocios (IdCompaniaRelacionada = tenant del usuario); ventas con IdCompania IN.
/// IdsLugaresVisibles: lugares del usuario + hijos; si tiene valores, las ventas se filtran además por estos lugares (solo su lugar y sucursales hijas).
/// </summary>
public record ContextoZonaUsuarioDto(
    Guid IdZona,
    bool EsUltimoNivel,
    IReadOnlyList<Guid> IdsZonasVisibles,
    bool IgnorarZonificacion = false,
    IReadOnlyList<Guid>? IdsLugaresVisibles = null,
    IReadOnlyList<Guid>? IdsTenantsVentasJerarquia = null
);
