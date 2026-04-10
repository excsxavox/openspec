using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Resuelve el multiplicador de puntos para cada fila de catálogo de agrupación usando
/// <c>RelacionId</c> de la agrupación (ids separados por coma) y filas <c>PUNTO</c> con <c>NUMERO_PUNTOS</c>.
/// </summary>
public static class IncentivosPuntosReferenciasCatalogoMultiplicadorHelper
{
    /// <summary>
    /// Recorre los ids en <paramref name="relacionIdsAgrupacionCsv"/> en orden; devuelve el <c>Valor</c> numérico
    /// de la primera fila con <c>Tipo=PUNTO</c>, <c>TipoParametro=NUMERO_PUNTOS</c> y <c>RelacionId</c> coincidente.
    /// </summary>
    /// <param name="relacionIdsAgrupacionCsv">Lista separada por comas (p. ej. desde <c>IncentivoParametros.RelacionId</c> de la agrupación).</param>
    /// <param name="parametros">Parámetros del incentivo en vigencia (misma lista que usa el detalle por puntos).</param>
    /// <returns><c>null</c> si no hay coincidencia o el valor no es numérico.</returns>
    public static decimal? ResolverMultiplicadorDesdeRelacionIdsPuntos(
        string? relacionIdsAgrupacionCsv,
        IReadOnlyList<ParametroIncentivoDto> parametros)
    {
        if (string.IsNullOrWhiteSpace(relacionIdsAgrupacionCsv) || parametros.Count == 0)
            return null;

        var filasPuntoNumero = parametros.Where(EsFilaPuntoNumeroPuntos).ToList();
        if (filasPuntoNumero.Count == 0)
            return null;

        var tokens = relacionIdsAgrupacionCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(t => !string.IsNullOrEmpty(t));

        return tokens
            .SelectMany(token => filasPuntoNumero.Select(p => MultiplicadorSiRelacionCoincide(token, p)))
            .FirstOrDefault(v => v.HasValue);
    }

    /// <summary>
    /// Si <paramref name="p"/> tiene <c>RelacionId</c> igual a <paramref name="token"/> (sin distinguir mayúsculas) y el valor es decimal, lo devuelve; si no, <c>null</c>.
    /// </summary>
    private static decimal? MultiplicadorSiRelacionCoincide(string token, ParametroIncentivoDto p)
    {
        if (!string.Equals(p.RelacionId?.Trim(), token, StringComparison.OrdinalIgnoreCase))
            return null;
        return TryParseValorDecimal(p.Valor, out var valor) ? valor : null;
    }

    private static bool EsFilaPuntoNumeroPuntos(ParametroIncentivoDto p) =>
        string.Equals(p.Tipo, IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoPunto, StringComparison.OrdinalIgnoreCase)
        && string.Equals(
            p.TipoParametro,
            IncentivosPuntosParametrizacionConstantes.TipoParametroNumeroPuntos,
            StringComparison.OrdinalIgnoreCase);

    private static bool TryParseValorDecimal(string valor, out decimal resultado)
    {
        resultado = default;
        if (string.IsNullOrWhiteSpace(valor))
        {
            return false;
        }

        return decimal.TryParse(
            valor.Trim(),
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out resultado);
    }
}
