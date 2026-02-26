namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Contexto de zona del usuario para filtrar ventas por jerarquía.
/// Si EsUltimoNivel es true, el usuario solo ve sus propias ventas (filtrar por IdVendedor).
/// Si es false, ve ventas de su zona y zonas hijas (IdsZonasVisibles).
/// Si IgnorarZonificacion es true (ej. rol "Administrador de Servicios"), no se aplica filtro por zona y se muestran todas las ventas.
/// IdsLugaresVisibles: lugares del usuario + hijos; si tiene valores, las ventas se filtran además por estos lugares (solo su lugar y sucursales hijas).
/// </summary>
public record ContextoZonaUsuarioDto(
    Guid IdZona,
    bool EsUltimoNivel,
    IReadOnlyList<Guid> IdsZonasVisibles,
    bool IgnorarZonificacion = false,
    IReadOnlyList<Guid>? IdsLugaresVisibles = null
);
