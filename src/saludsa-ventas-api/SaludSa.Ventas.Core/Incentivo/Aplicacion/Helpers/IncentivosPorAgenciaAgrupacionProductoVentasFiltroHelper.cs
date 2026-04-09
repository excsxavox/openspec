using System.Globalization;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Criterio materializado de una fila <c>AGRUPACION</c>: <see cref="IdParametroCatalogo"/> es el id en <c>Parametro</c>
/// (grupo o producto/plan según <see cref="EsPorGrupoProducto"/>); <see cref="IdsDesdeRelacionId"/> amplía la coincidencia
/// con ids listados en <c>RelacionId</c> (se comparan con <c>IdPlan</c> e <c>IdGrupoProducto</c> de la fila CUB).
/// </summary>
/// <param name="EsPorGrupoProducto"><c>true</c> si <c>TipoParametro</c> es agrupación por grupo de producto.</param>
/// <param name="IdParametroCatalogo">Entero parseado de <c>Parametro</c>.</param>
/// <param name="IdsDesdeRelacionId">Ids adicionales desde <c>RelacionId</c> (CSV).</param>
public readonly record struct IncentivosPorAgenciaAgrupacionCriterioCub(
    bool EsPorGrupoProducto,
    int IdParametroCatalogo,
    HashSet<int> IdsDesdeRelacionId);

/// <summary>
/// Filtra el universo de ventas+CUB usado para puntos y conteos mensuales según filas <c>IncentivoParametros</c> con <c>Tipo</c> = <c>AGRUPACION</c>:
/// <see cref="IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto"/> (<c>Ventas.IdGrupoProducto</c>)
/// o <see cref="IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorProducto"/> (<c>Ventas.IdPlan</c> / producto),
/// incluyendo ids declarados en <c>RelacionId</c> como lista separada por comas.
/// </summary>
public static class IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper
{
    /// <summary>
    /// Intenta leer criterios desde parámetros de incentivo; si no hay ninguna fila <c>AGRUPACION</c> válida, no debe aplicarse filtro.
    /// </summary>
    /// <param name="parametros">Lista devuelta por <c>ObtenerParametrosPorCodigoIncentivoAsync</c> u origen equivalente.</param>
    /// <param name="criterios">Filas <c>AGRUPACION</c> con id de <c>Parametro</c> y opcionalmente <c>RelacionId</c>; la fila CUB cumple si satisface cualquiera (OR).</param>
    /// <returns><c>true</c> si hay al menos un criterio parseable; en ese caso conviene filtrar.</returns>
    public static bool IntentarObtenerCriteriosAgrupacion(
        IReadOnlyList<ParametroIncentivoDto>? parametros,
        out IReadOnlyList<IncentivosPorAgenciaAgrupacionCriterioCub> criterios)
    {
        criterios = Array.Empty<IncentivosPorAgenciaAgrupacionCriterioCub>();
        if (parametros == null || parametros.Count == 0)
        {
            return false;
        }

        var lista = new List<IncentivosPorAgenciaAgrupacionCriterioCub>();
        foreach (var p in parametros)
        {
            if (!string.Equals(
                    p.Tipo,
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!IntentarParsearIdNumericoParametro(p.Parametro, out var idCatalogo))
            {
                continue;
            }

            var esGrupo = string.Equals(
                p.TipoParametro,
                IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto,
                StringComparison.OrdinalIgnoreCase);
            var esProducto = string.Equals(
                p.TipoParametro,
                IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
                StringComparison.OrdinalIgnoreCase);
            if (!esGrupo && !esProducto)
            {
                continue;
            }

            var desdeRelacion = IncentivoParametrosRelacionIdParser.ObtenerIdsNumericosRelacionId(p.RelacionId);
            lista.Add(new IncentivosPorAgenciaAgrupacionCriterioCub(esGrupo, idCatalogo, desdeRelacion));
        }

        if (lista.Count == 0)
        {
            return false;
        }

        criterios = lista;
        return true;
    }

    /// <summary>
    /// Indica si la fila de venta+CUB entra al universo según los criterios (OR entre filas de agrupación).
    /// </summary>
    public static bool FilaCumpleCriteriosAgrupacion(
        VentaConPrimeraCuotaCubPorRangoLectura fila,
        IReadOnlyList<IncentivosPorAgenciaAgrupacionCriterioCub> criterios)
    {
        ArgumentNullException.ThrowIfNull(fila);
        ArgumentNullException.ThrowIfNull(criterios);

        foreach (var c in criterios)
        {
            if (FilaCumpleUnCriterio(fila, c))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Replica la estructura mensual dejando solo filas que cumplen <see cref="FilaCumpleCriteriosAgrupacion"/>; recalcula cantidad y ejecutivos distintos.
    /// </summary>
    public static List<VentasPrimeraCuotaCubPorMesLectura> FiltrarAgrupadasPorMesPorCriteriosProducto(
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura> agrupadasPorMes,
        IReadOnlyList<IncentivosPorAgenciaAgrupacionCriterioCub> criterios)
    {
        ArgumentNullException.ThrowIfNull(agrupadasPorMes);
        ArgumentNullException.ThrowIfNull(criterios);
        var salida = new List<VentasPrimeraCuotaCubPorMesLectura>(agrupadasPorMes.Count);
        foreach (var mes in agrupadasPorMes)
        {
            var filas = mes.Filas
                .Where(f => FilaCumpleCriteriosAgrupacion(f, criterios))
                .ToList();
            var ejecutivos = filas.Select(f => f.IdVendedor).Distinct().Count();
            salida.Add(new VentasPrimeraCuotaCubPorMesLectura(
                mes.PrimerDiaMesCalendario,
                filas,
                filas.Count,
                ejecutivos));
        }

        return salida;
    }

    /// <summary>
    /// Alinea métricas «solo Affinity» (sin filas detalle) a los conteos del merge CUB ya filtrado por agrupación.
    /// </summary>
    public static List<VentasPrimeraCuotaCubPorMesLectura> ConstruirMetricasVentasPeriodoDesdeAgrupadasCub(
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura> agrupadasFiltradas)
    {
        ArgumentNullException.ThrowIfNull(agrupadasFiltradas);
        var salida = new List<VentasPrimeraCuotaCubPorMesLectura>(agrupadasFiltradas.Count);
        foreach (var mes in agrupadasFiltradas)
        {
            var ejecutivos = mes.Filas.Select(f => f.IdVendedor).Distinct().Count();
            salida.Add(new VentasPrimeraCuotaCubPorMesLectura(
                mes.PrimerDiaMesCalendario,
                new List<VentaConPrimeraCuotaCubPorRangoLectura>(),
                mes.Cantidad,
                ejecutivos));
        }

        return salida;
    }

    private static bool FilaCumpleUnCriterio(
        VentaConPrimeraCuotaCubPorRangoLectura fila,
        IncentivosPorAgenciaAgrupacionCriterioCub c)
    {
        var rel = c.IdsDesdeRelacionId;
        var enRelacion = rel.Count > 0
                         && (rel.Contains(fila.IdPlan) || rel.Contains(fila.IdGrupoProducto));

        if (c.EsPorGrupoProducto)
        {
            var porGrupo = fila.IdGrupoProducto == c.IdParametroCatalogo;
            return porGrupo || enRelacion;
        }

        var porPlanPrincipal = fila.IdPlan == c.IdParametroCatalogo;
        return porPlanPrincipal || enRelacion;
    }

    private static bool IntentarParsearIdNumericoParametro(string? parametro, out int id)
    {
        id = 0;
        if (string.IsNullOrWhiteSpace(parametro))
        {
            return false;
        }

        return int.TryParse(parametro.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id)
               && id > 0;
    }
}
