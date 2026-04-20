namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Filtro de consulta de ventas para resolver vendedores/gerentes desde zonificación.
/// </summary>
public sealed record ResumenIncentivosVentasFiltroConsultaDto(
    Guid IdCompania,
    DateTime FechaInicioReporte,
    DateTime FechaFinReporteExclusiva,
    string? CodigoPerfil,
    IReadOnlyList<Guid>? IdsLugares,
    IReadOnlyList<Guid>? IdsVendedores,
    IReadOnlyList<Guid>? IdsGerentes,
    IReadOnlySet<Guid>? IdsPerfilZonificacionPermitidos = null);
