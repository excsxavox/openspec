namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Contexto de zona del usuario para filtrar ventas por jerarquía.
/// Si EsUltimoNivel es true, el usuario solo ve sus propias ventas (filtrar por IdVendedor).
/// Si es false, ve ventas de su zona y zonas hijas (IdsZonasVisibles).
/// </summary>
public record ContextoZonaUsuarioDto(
    Guid IdZona,
    bool EsUltimoNivel,
    IReadOnlyList<Guid> IdsZonasVisibles
);
