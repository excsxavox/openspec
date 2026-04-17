using System.Globalization;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Aplica parámetros <c>ProductoPuntos_*</c> de <c>IncentivoParametros</c> cruzando textos de plan/producto/grupo del catálogo Affinity
/// y escribiendo en mapas por <see cref="PlanCompletoInfo.ProductoId"/> e <see cref="PlanCompletoInfo.GrupoProductoId"/> (no por <c>IdPlan</c>).
/// </summary>
public static class IncentivoParametrosPuntosCatalogoPlanHelper
{
    /// <summary>
    /// Completa mapas por <c>IdProducto</c> e <c>IdGrupoProducto</c> con filas cuyo <c>Parametro</c> empieza por
    /// <see cref="IncentivosPorAgenciaParametrizacionConstantes.PrefijoParametroProductoPuntos"/> y no es numérico;
    /// por cada plan del catálogo que coincide con la clave nombrada, asigna puntos al producto y/o grupo del plan cuando sus ids son mayores que cero.
    /// </summary>
    /// <param name="parametros">Parámetros del incentivo (misma lista que el armado numérico).</param>
    /// <param name="planesPorIdPlan">Planes del sponsor (gRPC catálogos).</param>
    /// <param name="puntosVentaNuevaPorProducto">Mapa venta nueva por <c>IdProducto</c>.</param>
    /// <param name="puntosUpgradePorProducto">Mapa upgrade por <c>IdProducto</c>.</param>
    /// <param name="puntosVentaNuevaPorGrupoProducto">Mapa venta nueva por <c>IdGrupoProducto</c>.</param>
    /// <param name="puntosUpgradePorGrupoProducto">Mapa upgrade por <c>IdGrupoProducto</c>.</param>
    public static void AplicarParametrosProductoNombradosConPlanesCatalogo(
        IReadOnlyList<ParametroIncentivoDto> parametros,
        IReadOnlyDictionary<int, PlanCompletoInfo> planesPorIdPlan,
        Dictionary<int, decimal> puntosVentaNuevaPorProducto,
        Dictionary<int, decimal> puntosUpgradePorProducto,
        Dictionary<int, decimal> puntosVentaNuevaPorGrupoProducto,
        Dictionary<int, decimal> puntosUpgradePorGrupoProducto)
    {
        ArgumentNullException.ThrowIfNull(parametros);
        ArgumentNullException.ThrowIfNull(planesPorIdPlan);
        ArgumentNullException.ThrowIfNull(puntosVentaNuevaPorProducto);
        ArgumentNullException.ThrowIfNull(puntosUpgradePorProducto);
        ArgumentNullException.ThrowIfNull(puntosVentaNuevaPorGrupoProducto);
        ArgumentNullException.ThrowIfNull(puntosUpgradePorGrupoProducto);
        if (planesPorIdPlan.Count == 0)
        {
            return;
        }

        var filas = ObtenerFilasProductoNombradoOrdenadas(parametros);
        if (filas.Count == 0)
        {
            return;
        }

        foreach (var plan in planesPorIdPlan.Values)
        {
            AplicarPrimeraFilaCoincidenteParaPlan(
                plan,
                filas,
                puntosVentaNuevaPorProducto,
                puntosUpgradePorProducto,
                puntosVentaNuevaPorGrupoProducto,
                puntosUpgradePorGrupoProducto);
        }
    }

    /// <summary>
    /// Filas <c>ProductoPuntos_*</c> nombradas (no numéricas), ordenadas por especificidad.
    /// </summary>
    private static List<FilaParametroProductoNombrado> ObtenerFilasProductoNombradoOrdenadas(
        IReadOnlyList<ParametroIncentivoDto> parametros) =>
        parametros
            .Where(p =>
                p.Parametro != null
                && string.Equals(
                    p.Tipo,
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroPresupuesto,
                    StringComparison.OrdinalIgnoreCase))
            .Select(IntentarCrearFilaProductoNombrado)
            .Where(x => x != null)
            .Cast<FilaParametroProductoNombrado>()
            .OrderBy(x => x.RangoEspecificidad)
            .ThenBy(x => x.SufijoOriginal, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>
    /// Aplica la primera fila de parámetro que coincide con el plan (orden de especificidad) y deja de buscar para ese plan.
    /// </summary>
    private static void AplicarPrimeraFilaCoincidenteParaPlan(
        PlanCompletoInfo plan,
        IReadOnlyList<FilaParametroProductoNombrado> filas,
        Dictionary<int, decimal> puntosVentaNuevaPorProducto,
        Dictionary<int, decimal> puntosUpgradePorProducto,
        Dictionary<int, decimal> puntosVentaNuevaPorGrupoProducto,
        Dictionary<int, decimal> puntosUpgradePorGrupoProducto)
    {
        foreach (var fila in filas)
        {
            if (!CoincideClaveSufijoConPlan(fila.ClaveNormalizada, plan))
            {
                continue;
            }

            AplicarPuntosDeFilaAPlan(
                plan,
                fila,
                puntosVentaNuevaPorProducto,
                puntosUpgradePorProducto,
                puntosVentaNuevaPorGrupoProducto,
                puntosUpgradePorGrupoProducto);
            return;
        }
    }

    private static void AplicarPuntosDeFilaAPlan(
        PlanCompletoInfo plan,
        FilaParametroProductoNombrado fila,
        Dictionary<int, decimal> puntosVentaNuevaPorProducto,
        Dictionary<int, decimal> puntosUpgradePorProducto,
        Dictionary<int, decimal> puntosVentaNuevaPorGrupoProducto,
        Dictionary<int, decimal> puntosUpgradePorGrupoProducto)
    {
        if (fila.EsUpgrade)
        {
            AsignarPuntosSiProductoValido(plan.ProductoId, fila.Puntos, puntosUpgradePorProducto);
            AsignarPuntosSiGrupoValido(plan.GrupoProductoId, fila.Puntos, puntosUpgradePorGrupoProducto);
            return;
        }

        AsignarPuntosSiProductoValido(plan.ProductoId, fila.Puntos, puntosVentaNuevaPorProducto);
        AsignarPuntosSiGrupoValido(plan.GrupoProductoId, fila.Puntos, puntosVentaNuevaPorGrupoProducto);
    }

    private static void AsignarPuntosSiProductoValido(int productoId, decimal puntos, Dictionary<int, decimal> destino)
    {
        if (productoId > 0)
        {
            destino[productoId] = puntos;
        }
    }

    private static void AsignarPuntosSiGrupoValido(int? grupoProductoId, decimal puntos, Dictionary<int, decimal> destino)
    {
        if (grupoProductoId is > 0)
        {
            destino[grupoProductoId.Value] = puntos;
        }
    }

    private static FilaParametroProductoNombrado? IntentarCrearFilaProductoNombrado(ParametroIncentivoDto p)
    {
        var par = p.Parametro!.Trim();
        if (int.TryParse(par, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            return null;
        }

        var prefijo = IncentivosPorAgenciaParametrizacionConstantes.PrefijoParametroProductoPuntos;
        if (!par.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var sufijo = par[prefijo.Length..].Trim();
        if (string.IsNullOrWhiteSpace(sufijo))
        {
            return null;
        }

        var textoValor = p.Valor?.Trim() ?? string.Empty;
        if (!decimal.TryParse(textoValor, NumberStyles.Number, CultureInfo.InvariantCulture, out var pts)
            && !decimal.TryParse(textoValor, NumberStyles.Number, CultureInfo.GetCultureInfo("es-ES"), out pts))
        {
            return null;
        }

        var clave = NormalizarClaveSufijo(sufijo);
        var rango = ObtenerRangoEspecificidad(clave);
        var esUpgrade = EsFilaPuntosUpgrade(p);
        return new FilaParametroProductoNombrado(sufijo, clave, pts, esUpgrade, rango);
    }

    private static bool EsFilaPuntosUpgrade(ParametroIncentivoDto p)
    {
        if (string.Equals(
                p.TipoParametro?.Trim(),
                IncentivosPorAgenciaParametrizacionConstantes.TipoParametroPuntosPlanUpgrade,
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var nombre = p.Parametro ?? string.Empty;
        return nombre.Contains("Upgrade", StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizarClaveSufijo(string sufijo) =>
        sufijo.Replace("_", string.Empty, StringComparison.Ordinal).ToUpperInvariant();

    /// <summary>
    /// Menor valor = más específico; se evalúa antes al ordenar filas.
    /// </summary>
    private static int ObtenerRangoEspecificidad(string claveNormalizada) =>
        claveNormalizada switch
        {
            "FAMILIAPROTEGIDAPLUS" or "UPGRADEFPAFPLUS" => 5,
            "EMPRESAPROTEGIDAPYMES" or "HOGARPROTEGIDO" => 10,
            "FAMILIAPROTEGIDA" => 15,
            _ => 50
        };

    private static bool CoincideClaveSufijoConPlan(string claveNormalizada, PlanCompletoInfo plan)
    {
        var texto = ComponerTextoComparable(plan);
        return claveNormalizada switch
        {
            "FAMILIAPROTEGIDAPLUS" => ContieneFamiliaProtegida(texto) && ContienePlus(texto),
            "FAMILIAPROTEGIDA" => ContieneFamiliaProtegida(texto) && !ContienePlus(texto),
            "EMPRESAPROTEGIDAPYMES" => Contiene(texto, "empresa") && ContieneAlguno(texto, "pyme", "pymes"),
            "HOGARPROTEGIDO" => Contiene(texto, "hogar"),
            "UPGRADEFPAFPLUS" => ContieneFamiliaProtegida(texto) && ContienePlus(texto),
            _ => false
        };
    }

    private static string ComponerTextoComparable(PlanCompletoInfo plan) =>
        $"{plan.PlanNombre} {plan.ProductoNombre} {plan.GrupoProductoNombre}";

    private static bool ContienePlus(string texto) => Contiene(texto, "plus");

    private static bool ContieneFamiliaProtegida(string texto) =>
        Contiene(texto, GrupoProductoCatalogoConstantes.TextoParcialNombreGrupoFamiliaProtegida);

    private static bool Contiene(string texto, string fragmento) =>
        texto.Contains(fragmento, StringComparison.OrdinalIgnoreCase);

    private static bool ContieneAlguno(string texto, params string[] fragmentos) =>
        fragmentos.Any(f => Contiene(texto, f));

    private sealed record FilaParametroProductoNombrado(
        string SufijoOriginal,
        string ClaveNormalizada,
        decimal Puntos,
        bool EsUpgrade,
        int RangoEspecificidad);
}
