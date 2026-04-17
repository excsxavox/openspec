using System.Globalization;
using System.Linq;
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
    /// Construye mapas de puntos desde filas presupuesto: <c>Parametro</c> numérico (IdPlan) y, si hay catálogo,
    /// filas <c>ProductoPuntos_*</c> resueltas contra <see cref="PlanCompletoInfo"/> en mapas por <c>IdProducto</c> e <c>IdGrupoProducto</c>
    /// (ver <see cref="IncentivoParametrosPuntosCatalogoPlanHelper.AplicarParametrosProductoNombradosConPlanesCatalogo"/>).
    /// </summary>
    /// <param name="parametros">Parámetros vigentes del incentivo.</param>
    /// <param name="planesPorIdPlan">Opcional; planes del sponsor (Affinity) para cruzar nombres de producto.</param>
    /// <returns>Mapas venta nueva y upgrade por <c>IdPlan</c>, por <c>IdGrupoProducto</c> y por <c>IdProducto</c> cuando <c>Tipo=PUNTO</c> lo indica.</returns>
    public static (
        Dictionary<int, decimal> PuntosVentaNueva,
        Dictionary<int, decimal> PuntosUpgrade,
        Dictionary<int, decimal> PuntosVentaNuevaPorGrupoProducto,
        Dictionary<int, decimal> PuntosUpgradePorGrupoProducto,
        Dictionary<int, decimal> PuntosVentaNuevaPorProducto,
        Dictionary<int, decimal> PuntosUpgradePorProducto) ConstruirMapasPuntosPorPlanDesdeParametros(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        IReadOnlyDictionary<int, PlanCompletoInfo>? planesPorIdPlan = null)
    {
        var (ventaNueva, upgrade) = ConstruirMapasPuntosNumericosPorPlanDesdeParametros(parametros);
        var ventaNuevaGrupo = new Dictionary<int, decimal>();
        var upgradeGrupo = new Dictionary<int, decimal>();
        var ventaNuevaProducto = new Dictionary<int, decimal>();
        var upgradeProducto = new Dictionary<int, decimal>();
        if (planesPorIdPlan != null && planesPorIdPlan.Count > 0)
        {
            IncentivoParametrosPuntosCatalogoPlanHelper.AplicarParametrosProductoNombradosConPlanesCatalogo(
                parametros,
                planesPorIdPlan,
                ventaNuevaProducto,
                upgradeProducto,
                ventaNuevaGrupo,
                upgradeGrupo);
        }

        AplicarFilasTipoPuntoRelacionId(
            parametros,
            ventaNueva,
            upgrade,
            ventaNuevaGrupo,
            upgradeGrupo,
            ventaNuevaProducto,
            upgradeProducto);
        return (ventaNueva, upgrade, ventaNuevaGrupo, upgradeGrupo, ventaNuevaProducto, upgradeProducto);
    }

    private static void AplicarFilasTipoPuntoRelacionId(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        Dictionary<int, decimal> porPlanNueva,
        Dictionary<int, decimal> porPlanUpgrade,
        Dictionary<int, decimal> porGrupoNueva,
        Dictionary<int, decimal> porGrupoUpgrade,
        Dictionary<int, decimal> porProductoNueva,
        Dictionary<int, decimal> porProductoUpgrade)
    {
        if (parametros == null || parametros.Count == 0)
        {
            return;
        }

        foreach (var p in parametros.OrderBy(x => x.VigenciaDesde))
        {
            AplicarUnaFilaTipoPuntoRelacionIdSiCorresponde(
                p,
                porPlanNueva,
                porPlanUpgrade,
                porGrupoNueva,
                porGrupoUpgrade,
                porProductoNueva,
                porProductoUpgrade);
        }
    }

    /// <summary>
    /// Si la fila es <c>Tipo=PUNTO</c> con valor numérico e ids en <c>RelacionId</c>, escribe puntos en el mapa que corresponda a <c>TipoParametro</c>.
    /// </summary>
    private static void AplicarUnaFilaTipoPuntoRelacionIdSiCorresponde(
        ParametroIncentivoDto p,
        Dictionary<int, decimal> porPlanNueva,
        Dictionary<int, decimal> porPlanUpgrade,
        Dictionary<int, decimal> porGrupoNueva,
        Dictionary<int, decimal> porGrupoUpgrade,
        Dictionary<int, decimal> porProductoNueva,
        Dictionary<int, decimal> porProductoUpgrade)
    {
        if (!EsTipoParametroIncentivoPunto(p))
        {
            return;
        }

        if (!IntentarParsePuntosDesdeValorParametro(p.Valor, out var puntos))
        {
            return;
        }

        var ids = IncentivoParametrosRelacionIdParser.ObtenerIdsNumericosRelacionId(p.RelacionId);
        if (ids.Count == 0)
        {
            return;
        }

        var destino = ResolverDiccionarioDestinoPorTipoParametroPunto(
            p.TipoParametro,
            porPlanNueva,
            porPlanUpgrade,
            porGrupoNueva,
            porGrupoUpgrade,
            porProductoNueva,
            porProductoUpgrade);
        if (destino == null)
        {
            return;
        }

        AsignarPuntosPorIdsEnDestino(destino, ids, puntos);
    }

    /// <summary>
    /// Indica si <paramref name="p"/>.<c>Tipo</c> es el literal de filas <c>PUNTO</c> de incentivos por puntos.
    /// </summary>
    private static bool EsTipoParametroIncentivoPunto(ParametroIncentivoDto p)
    {
        return string.Equals(
            p.Tipo,
            IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto,
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Intenta interpretar <paramref name="valor"/> como decimal (invariante o <c>es-ES</c>).
    /// </summary>
    private static bool IntentarParsePuntosDesdeValorParametro(string? valor, out decimal puntos)
    {
        puntos = 0;
        if (string.IsNullOrWhiteSpace(valor))
        {
            return false;
        }

        var textoValor = valor.Trim();
        return decimal.TryParse(textoValor, NumberStyles.Number, CultureInfo.InvariantCulture, out puntos)
            || decimal.TryParse(textoValor, NumberStyles.Number, CultureInfo.GetCultureInfo("es-ES"), out puntos);
    }

    /// <summary>
    /// Elige el diccionario destino según <c>TipoParametro</c> de la fila <c>PUNTO</c>.
    /// </summary>
    private static Dictionary<int, decimal>? ResolverDiccionarioDestinoPorTipoParametroPunto(
        string? tipoParametro,
        Dictionary<int, decimal> porPlanNueva,
        Dictionary<int, decimal> porPlanUpgrade,
        Dictionary<int, decimal> porGrupoNueva,
        Dictionary<int, decimal> porGrupoUpgrade,
        Dictionary<int, decimal> porProductoNueva,
        Dictionary<int, decimal> porProductoUpgrade)
    {
        var tp = tipoParametro?.Trim() ?? string.Empty;
        if (string.Equals(tp, IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos, StringComparison.OrdinalIgnoreCase))
        {
            return porPlanNueva;
        }

        if (string.Equals(tp, IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosUpgrade, StringComparison.OrdinalIgnoreCase))
        {
            return porPlanUpgrade;
        }

        if (string.Equals(tp, IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosPorGrupoProducto, StringComparison.OrdinalIgnoreCase))
        {
            return porGrupoNueva;
        }

        if (string.Equals(tp, IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosUpgradePorGrupoProducto, StringComparison.OrdinalIgnoreCase))
        {
            return porGrupoUpgrade;
        }

        if (string.Equals(tp, IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosPorProducto, StringComparison.OrdinalIgnoreCase))
        {
            return porProductoNueva;
        }

        if (string.Equals(tp, IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosUpgradePorProducto, StringComparison.OrdinalIgnoreCase))
        {
            return porProductoUpgrade;
        }

        return null;
    }

    /// <summary>
    /// Asigna el mismo valor de puntos a cada id en el mapa destino.
    /// </summary>
    private static void AsignarPuntosPorIdsEnDestino(
        Dictionary<int, decimal> destino,
        IEnumerable<int> ids,
        decimal puntos)
    {
        foreach (var id in ids)
        {
            destino[id] = puntos;
        }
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
