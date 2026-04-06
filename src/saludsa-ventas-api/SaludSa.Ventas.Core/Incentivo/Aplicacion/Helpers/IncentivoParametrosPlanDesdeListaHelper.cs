using System.Globalization;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Construye mapas de puntos por plan desde filas de <c>IncentivoParametros</c>, alineado al informe Internacional y a incentivos por agencia.
/// </summary>
public static class IncentivoParametrosPlanDesdeListaHelper
{
    /// <summary>
    /// Construye mapas IdPlan → puntos desde filas presupuesto: <c>Parametro</c> numérico (IdPlan) y, si hay catálogo,
    /// filas <c>ProductoPuntos_*</c> resueltas contra <see cref="PlanCompletoInfo"/>.
    /// </summary>
    /// <param name="parametros">Parámetros vigentes del incentivo.</param>
    /// <param name="planesPorIdPlan">Opcional; planes del sponsor (Affinity) para cruzar nombres de producto.</param>
    /// <returns>Mapas venta nueva y upgrade.</returns>
    public static (Dictionary<int, decimal> PuntosVentaNueva, Dictionary<int, decimal> PuntosUpgrade) ConstruirMapasPuntosPorPlanDesdeParametros(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesPorIdPlan = null)
    {
        var (ventaNueva, upgrade) = ConstruirMapasPuntosNumericosPorPlanDesdeParametros(parametros);
        if (planesPorIdPlan != null && planesPorIdPlan.Count > 0)
        {
            IncentivoParametrosPuntosCatalogoPlanHelper.AplicarParametrosProductoNombradosConPlanesCatalogo(
                parametros,
                planesPorIdPlan,
                ventaNueva,
                upgrade);
        }

        return (ventaNueva, upgrade);
    }

    private static (Dictionary<int, decimal> PuntosVentaNueva, Dictionary<int, decimal> PuntosUpgrade)
        ConstruirMapasPuntosNumericosPorPlanDesdeParametros(IReadOnlyList<ParametroIncentivoDto> parametros)
    {
        var ventaNueva = new Dictionary<int, decimal>();
        var upgrade = new Dictionary<int, decimal>();
        if (parametros == null || parametros.Count == 0)
        {
            return (ventaNueva, upgrade);
        }

        foreach (var grupo in parametros
                     .Where(p =>
                         p.Parametro != null
                         && !string.IsNullOrWhiteSpace(p.Valor)
                         && string.Equals(
                             p.Tipo,
                             IncentivosPorAgenciaParametrizacionConstantes.TipoParametroPresupuesto,
                             StringComparison.OrdinalIgnoreCase))
                     .Select(p =>
                     {
                         var okPlan = int.TryParse(p.Parametro!.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var idPlan);
                         var textoValor = p.Valor!.Trim();
                         var okValor = decimal.TryParse(textoValor, NumberStyles.Number, CultureInfo.InvariantCulture, out var puntos)
                             || decimal.TryParse(textoValor, NumberStyles.Number, CultureInfo.GetCultureInfo("es-ES"), out puntos);
                         return (ok: okPlan && okValor, idPlan, puntos, p.TipoParametro);
                     })
                     .Where(t => t.ok)
                     .GroupBy(t => t.idPlan))
        {
            var ultimo = grupo.Last();
            var esUpgrade = string.Equals(
                ultimo.TipoParametro?.Trim(),
                IncentivosPorAgenciaParametrizacionConstantes.TipoParametroPuntosPlanUpgrade,
                StringComparison.OrdinalIgnoreCase);
            if (esUpgrade)
            {
                upgrade[ultimo.idPlan] = ultimo.puntos;
            }
            else
            {
                ventaNueva[ultimo.idPlan] = ultimo.puntos;
            }
        }

        return (ventaNueva, upgrade);
    }

    /// <summary>
    /// Intenta leer un decimal de una fila <c>presupuesto</c> por nombre de <c>Parametro</c>.
    /// </summary>
    public static bool IntentarObtenerDecimalParametroPresupuesto(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        string nombreParametro,
        out decimal valor)
    {
        valor = 0;
        var fila = parametros.FirstOrDefault(p =>
            p.Parametro != null
            && string.Equals(p.Tipo, IncentivosPorAgenciaParametrizacionConstantes.TipoParametroPresupuesto, StringComparison.OrdinalIgnoreCase)
            && string.Equals(p.Parametro, nombreParametro, StringComparison.Ordinal));

        if (fila == null || string.IsNullOrWhiteSpace(fila.Valor))
        {
            return false;
        }

        var texto = fila.Valor.Trim();
        return decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out valor)
            || decimal.TryParse(texto, NumberStyles.Number, CultureInfo.GetCultureInfo("es-ES"), out valor);
    }
}
