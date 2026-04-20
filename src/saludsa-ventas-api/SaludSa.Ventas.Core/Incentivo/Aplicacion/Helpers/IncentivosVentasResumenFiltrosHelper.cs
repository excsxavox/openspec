using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using Zv = SaludSa.Ventas.Core.ZonificacionVenta.Entidades;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Resolución de conjuntos de vendedores/gerentes para el resumen por ventas.
/// </summary>
public static class IncentivosVentasResumenFiltrosHelper
{
    /// <summary>
    /// Indica si el informe es de perfil gerente.
    /// </summary>
    public static bool EsPerfilGerenteInforme(string? codigoPerfil) =>
        IncentivosVentasZonificacionHelper.CodigoContienePerfil(codigoPerfil, IncentivosVentasZonificacionHelper.CodigoPerfilGerente);

    /// <summary>
    /// Conjunto de vendedores para la consulta SQL; null sin restricción.
    /// </summary>
    public static HashSet<Guid>? ResolverIdsVendedoresConsulta(
        ResumenIncentivosVentasFiltroConsultaDto filtro,
        IReadOnlyList<Zv.ZonificacionVenta> zonas)
    {
        if (EsPerfilGerenteInforme(filtro.CodigoPerfil) && filtro.IdsGerentes is { Count: > 0 })
        {
            var idsDesdeVendedores = filtro.IdsVendedores == null
                ? Enumerable.Empty<Guid>()
                : filtro.IdsVendedores.Where(x => x != Guid.Empty);

            var idsDesdeGerentesYComisionados = filtro.IdsGerentes
                .Where(g => g != Guid.Empty)
                .SelectMany(g =>
                    new[] { g }.Concat(IncentivosVentasZonificacionHelper.ObtenerComisionadosEnEquipoDeGerente(
                        zonas, filtro.IdCompania, g, filtro.FechaInicioReporte, filtro.FechaFinReporteExclusiva)));

            var setGerente = idsDesdeVendedores.Concat(idsDesdeGerentesYComisionados).ToHashSet();
            return setGerente.Count > 0 ? setGerente : null;
        }

        if (filtro.IdsVendedores is { Count: > 0 })
            return filtro.IdsVendedores.Where(x => x != Guid.Empty).ToHashSet();

        if (filtro.IdsLugares is { Count: > 0 })
        {
            var porZonificacion = IncentivosVentasZonificacionHelper.ObtenerIdsUsuarioPorLugaresYPerfilInforme(
                zonas,
                filtro.IdCompania,
                filtro.FechaInicioReporte,
                filtro.FechaFinReporteExclusiva,
                filtro.IdsLugares,
                filtro.CodigoPerfil);
            // Si la carga de zonificación no devolvió filas alineadas al contrato (p. ej. IdPerfil en BD distinto al de perfiles),
            // un HashSet vacío haría que la consulta de ventas no devolviera ninguna fila. null = no restringir por vendedor.
            return porZonificacion.Count > 0 ? porZonificacion : null;
        }

        return null;
    }

    /// <summary>
    /// Amplía vendedores con equipo COMISIONA/VENDEDOR del gerente.
    /// </summary>
    public static HashSet<Guid>? AmpliarIdsParaConsultaIncentivosVentas(
        HashSet<Guid>? idsVendedoresSet,
        ResumenIncentivosVentasFiltroConsultaDto filtro,
        IReadOnlyList<Zv.ZonificacionVenta> zonas)
    {
        if (idsVendedoresSet == null || !EsPerfilGerenteInforme(filtro.CodigoPerfil))
            return idsVendedoresSet;

        var idsGerentesInforme = ResolverIdsGerentesParaResumenIncentivosVentas(filtro, zonas);
        if (idsGerentesInforme.Count == 0)
            return idsVendedoresSet;

        idsVendedoresSet.UnionWith(
            idsGerentesInforme
                .Where(g => g != Guid.Empty)
                .SelectMany(g => IncentivosVentasZonificacionHelper.ObtenerEquipoGerenteIncentivosVentas(
                    zonas, filtro.IdCompania, g, filtro.FechaInicioReporte, filtro.FechaFinReporteExclusiva)));

        return idsVendedoresSet;
    }

    /// <summary>
    /// Gerentes explícitos o inferidos por lugares.
    /// </summary>
    public static List<Guid> ResolverIdsGerentesParaResumenIncentivosVentas(
        ResumenIncentivosVentasFiltroConsultaDto filtro,
        IReadOnlyList<Zv.ZonificacionVenta> zonas)
    {
        if (!EsPerfilGerenteInforme(filtro.CodigoPerfil))
            return new List<Guid>();

        if (filtro.IdsGerentes is { Count: > 0 })
            return filtro.IdsGerentes.Where(g => g != Guid.Empty).Distinct().OrderBy(x => x).ToList();

        if (filtro.IdsLugares is not { Count: > 0 })
            return new List<Guid>();

        return IncentivosVentasZonificacionHelper.ObtenerIdsGerentesPorLugaresEnPeriodo(
                zonas,
                filtro.IdCompania,
                filtro.IdsLugares,
                filtro.FechaInicioReporte,
                filtro.FechaFinReporteExclusiva)
            .OrderBy(x => x)
            .ToList();
    }

    /// <summary>
    /// Gerente y vendedores del equipo en el período (zonificación: mismo lugar que la gerencia, solape de fechas y <c>CodigoPerfil</c> con VENDEDOR).
    /// </summary>
    public static GerenteEquipoIncentivosVentasDto ConstruirFiltroGerenteIncentivosVentasDesdeZonificacion(
        IReadOnlyList<Zv.ZonificacionVenta> zonas,
        ResumenIncentivosVentasFiltroConsultaDto filtro,
        Guid idGerente)
    {
        var equipo = IncentivosVentasZonificacionHelper.ObtenerEquipoGerenteIncentivosVentas(
            zonas, filtro.IdCompania, idGerente, filtro.FechaInicioReporte, filtro.FechaFinReporteExclusiva);
        return new GerenteEquipoIncentivosVentasDto(idGerente, equipo.ToList());
    }

    /// <summary>
    /// Unión gerentes y vendedores para filtrar carga de zonificación cuando no hay lugares.
    /// </summary>
    public static IReadOnlyList<Guid>? ObtenerIdsUsuariosGerentesYVendedoresParaCargaZonificacion(
        ResumenIncentivosVentasFiltroConsultaDto filtro)
    {
        var tieneGerentes = filtro.IdsGerentes is { Count: > 0 };
        var tieneVendedores = filtro.IdsVendedores is { Count: > 0 };
        if (!tieneGerentes && !tieneVendedores)
            return null;

        var lista = new List<Guid>();
        if (tieneGerentes)
            lista.AddRange(filtro.IdsGerentes!);
        if (tieneVendedores)
            lista.AddRange(filtro.IdsVendedores!);

        return lista.Where(static x => x != Guid.Empty).Distinct().ToList();
    }
}
