using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Resuelve el multiplicador de puntos para cada fila de catálogo de agrupación usando
/// <c>RelacionId</c> de la agrupación (varios ids separados por coma) y filas <c>Tipo=PUNTO</c> cuyo <c>RelacionId</c> es un solo id.
/// </summary>
public static class IncentivosPuntosReferenciasCatalogoMultiplicadorHelper
{
    /// <summary>
    /// Parte el <c>RelacionId</c> de la agrupación por comas y recorre cada token en orden.
    /// Para el primer token que encuentre una fila <c>Tipo=PUNTO</c> con <c>Parametro=CANTIDAD</c>, el mismo <c>RelacionId</c> que el token
    /// (comparación textual, sin distinguir mayúsculas) y <c>Valor</c> numérico, devuelve ese valor.
    /// En cada token se busca primero <c>TipoParametro=NUMERO_PUNTOS</c> (orden de aparición en <paramref name="parametros"/>);
    /// si no hay coincidencia, se intenta <c>NUMERO_PUNTOS_UPGRADE</c>.
    /// </summary>
    /// <param name="relacionIdsAgrupacionCsv">Lista separada por comas (p. ej. desde <c>IncentivoParametros.RelacionId</c> de la agrupación).</param>
    /// <param name="parametros">Parámetros del incentivo en vigencia (agrupación + filas punto en la misma colección).</param>
    /// <returns><c>null</c> si no hay coincidencia o el valor no es numérico.</returns>
    public static decimal? ResolverMultiplicadorDesdeRelacionIdsPuntos(
        string? relacionIdsAgrupacionCsv,
        IReadOnlyList<ParametroIncentivoDto> parametros)
    {
        if (string.IsNullOrWhiteSpace(relacionIdsAgrupacionCsv) || parametros.Count == 0)
            return null;

        var tokens = relacionIdsAgrupacionCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(t => !string.IsNullOrEmpty(t))
            .ToList();
        if (tokens.Count == 0)
            return null;

        foreach (var token in tokens)
        {
            var desdeVentaNueva = ResolverPrimerValorPuntoParaToken(
                token,
                parametros,
                IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos);
            if (desdeVentaNueva.HasValue)
            {
                return desdeVentaNueva;
            }

            var desdeUpgrade = ResolverPrimerValorPuntoParaToken(
                token,
                parametros,
                IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntosUpgrade);
            if (desdeUpgrade.HasValue)
            {
                return desdeUpgrade;
            }
        }

        return null;
    }

    private static decimal? ResolverPrimerValorPuntoParaToken(
        string token,
        IReadOnlyList<ParametroIncentivoDto> parametros,
        string tipoParametroPuntoEsperado)
    {
        foreach (var p in parametros)
        {
            if (!EsFilaPuntoConTipoParametro(p, tipoParametroPuntoEsperado))
            {
                continue;
            }

            var m = MultiplicadorSiRelacionCoincide(token, p);
            if (m.HasValue)
            {
                return m;
            }
        }

        return null;
    }

    private static bool EsFilaPuntoConTipoParametro(ParametroIncentivoDto p, string tipoParametroEsperado) =>
        string.Equals(p.Tipo, IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto, StringComparison.OrdinalIgnoreCase)
        && string.Equals(
            (p.Parametro ?? string.Empty).Trim(),
            IncentivosPuntosParametrizacionConstantes.ParametroFilaTipoPuntoCantidad,
            StringComparison.OrdinalIgnoreCase)
        && string.Equals(p.TipoParametro, tipoParametroEsperado, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Si <paramref name="p"/> tiene <c>RelacionId</c> igual a <paramref name="token"/> (sin distinguir mayúsculas) y el valor es decimal, lo devuelve; si no, <c>null</c>.
    /// </summary>
    private static decimal? MultiplicadorSiRelacionCoincide(string token, ParametroIncentivoDto p)
    {
        if (!string.Equals(p.RelacionId?.Trim(), token, StringComparison.OrdinalIgnoreCase))
            return null;
        return TryParseValorDecimal(p.Valor, out var valor) ? valor : null;
    }

    private static bool TryParseValorDecimal(string valor, out decimal resultado)
    {
        resultado = default;
        if (string.IsNullOrWhiteSpace(valor))
        {
            return false;
        }

        var texto = valor.Trim();
        if (decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out resultado))
        {
            return true;
        }

        return decimal.TryParse(texto, NumberStyles.Number, CultureInfo.GetCultureInfo("es-ES"), out resultado);
    }
}
