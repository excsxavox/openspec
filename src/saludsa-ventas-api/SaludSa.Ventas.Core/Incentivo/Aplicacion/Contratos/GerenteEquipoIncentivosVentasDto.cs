namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Gerente y equipo (COMISIONA / VENDEDOR en lugares de gerencia).
/// </summary>
public sealed record GerenteEquipoIncentivosVentasDto(Guid IdGerente, IReadOnlyList<Guid> VendedoresEquipo);
