using System.Globalization;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Filtra el universo de ventas+CUB usado para puntos y conteos mensuales según filas <c>IncentivoParametros</c> con <c>Tipo</c> = <c>AGRUPACION</c>:
/// <see cref="IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto"/> (<c>Ventas.IdGrupoProducto</c>)
/// o <see cref="IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorProducto"/> (<c>Ventas.IdPlan</c>).
/// </summary>
public static class IncentivosPorAgenciaAgrupacionProductoVentasFiltroHelper
{
    /// <summary>
    /// Intenta leer criterios numéricos desde parámetros de incentivo; si no hay ningún id válido, no debe aplicarse filtro.
    /// </summary>
    /// <param name="parametros">Lista devuelta por <c>ObtenerParametrosPorCodigoIncentivoAsync</c> u origen equivalente.</param>
    /// <param name="idsGrupoProducto">Ids de grupo de producto requeridos (OR entre filas de este tipo).</param>
    /// <param name="idsPlan">Ids de plan/producto requeridos (OR entre filas de este tipo).</param>
    /// <returns><c>true</c> si hay al menos un criterio parseable; en ese caso conviene filtrar.</returns>
    public static bool IntentarObtenerCriteriosAgrupacion(
        IReadOnlyList<ParametroIncentivoDto>? parametros,
        out HashSet<int> idsGrupoProducto,
        out HashSet<int> idsPlan)
    {
        idsGrupoProducto = new HashSet<int>();
        idsPlan = new HashSet<int>();
        if (parametros == null || parametros.Count == 0)
        {
            return false;
        }

        foreach (var p in parametros)
        {
            if (!string.Equals(
                    p.Tipo,
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!IntentarParsearIdNumericoParametro(p.Parametro, out var id))
            {
                continue;
            }

            if (string.Equals(
                    p.TipoParametro,
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto,
                    StringComparison.OrdinalIgnoreCase))
            {
                idsGrupoProducto.Add(id);
            }
            else if (string.Equals(
                         p.TipoParametro,
                         IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
                         StringComparison.OrdinalIgnoreCase))
            {
                idsPlan.Add(id);
            }
        }

        return idsGrupoProducto.Count > 0 || idsPlan.Count > 0;
    }

    /// <summary>
    /// Indica si la fila de venta+CUB entra al universo según los criterios (OR entre grupo y plan).
    /// </summary>
    public static bool FilaCumpleCriteriosAgrupacion(
        VentaConPrimeraCuotaCubPorRangoLectura fila,
        HashSet<int> idsGrupoProducto,
        HashSet<int> idsPlan)
    {
        ArgumentNullException.ThrowIfNull(fila);
        ArgumentNullException.ThrowIfNull(idsGrupoProducto);
        ArgumentNullException.ThrowIfNull(idsPlan);

        var porGrupo = idsGrupoProducto.Count > 0 && idsGrupoProducto.Contains(fila.IdGrupoProducto);
        var porPlan = idsPlan.Count > 0 && idsPlan.Contains(fila.IdPlan);
        return porGrupo || porPlan;
    }

    /// <summary>
    /// Replica la estructura mensual dejando solo filas que cumplen <see cref="FilaCumpleCriteriosAgrupacion"/>; recalcula cantidad y ejecutivos distintos.
    /// </summary>
    public static List<VentasPrimeraCuotaCubPorMesLectura> FiltrarAgrupadasPorMesPorCriteriosProducto(
        IReadOnlyList<VentasPrimeraCuotaCubPorMesLectura> agrupadasPorMes,
        HashSet<int> idsGrupoProducto,
        HashSet<int> idsPlan)
    {
        ArgumentNullException.ThrowIfNull(agrupadasPorMes);
        var salida = new List<VentasPrimeraCuotaCubPorMesLectura>(agrupadasPorMes.Count);
        foreach (var mes in agrupadasPorMes)
        {
            var filas = mes.Filas
                .Where(f => FilaCumpleCriteriosAgrupacion(f, idsGrupoProducto, idsPlan))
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
