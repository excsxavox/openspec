using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Relaciona filas <c>VALOR_MONETARIO</c> y <c>CANTIDAD</c> por el sufijo numérico de <see cref="ParametroIncentivoDto.Parametro"/>.
/// </summary>
public static class IncentivoParametroMetaTramoEmparejamientoHelper
{
    /// <summary>
    /// Obtiene el índice de tramo desde <c>Parametro</c>: dígitos finales del texto; si no hay dígitos al final, devuelve <c>0</c>.
    /// </summary>
    /// <param name="parametro">Valor de columna <c>Parametro</c> (p. ej. <c>CMP_NUMERO_METAS2</c>).</param>
    /// <returns>Índice no negativo.</returns>
    public static int ResolverIndiceTramoDesdeParametro(string? parametro)
    {
        if (string.IsNullOrWhiteSpace(parametro))
        {
            return 0;
        }

        var t = parametro.TrimEnd();
        var indiceUltimoNoDigito = t.Length - 1;
        while (indiceUltimoNoDigito >= 0 && char.IsDigit(t[indiceUltimoNoDigito]))
        {
            indiceUltimoNoDigito--;
        }

        if (indiceUltimoNoDigito == t.Length - 1)
        {
            return 0;
        }

        var digitos = t[(indiceUltimoNoDigito + 1)..];
        return int.TryParse(digitos, NumberStyles.Integer, CultureInfo.InvariantCulture, out var indice)
            ? indice
            : 0;
    }

    /// <summary>
    /// Une listas de monetarios y cantidades en un solo detalle por índice de tramo.
    /// Si hay varias filas con el mismo índice en una misma lista, se toma la primera.
    /// </summary>
    /// <param name="parametrosValorMonetario">Filas <c>VALOR_MONETARIO</c>.</param>
    /// <param name="parametrosCantidad">Filas <c>CANTIDAD</c>.</param>
    /// <returns>Tramos ordenados por <see cref="IncentivoParametroMetaTramoPareadoDto.IndiceTramo"/>.</returns>
    public static List<IncentivoParametroMetaTramoPareadoDto> EmparejarValorMonetarioYCantidadPorIndiceTramo(
        IEnumerable<ParametroIncentivoDto>? parametrosValorMonetario,
        IEnumerable<ParametroIncentivoDto>? parametrosCantidad)
    {
        var monetarios = parametrosValorMonetario?.ToList() ?? new List<ParametroIncentivoDto>();
        var cantidades = parametrosCantidad?.ToList() ?? new List<ParametroIncentivoDto>();

        var monetarioPorIndice = monetarios
            .GroupBy(m => ResolverIndiceTramoDesdeParametro(m.Parametro))
            .ToDictionary(g => g.Key, g => g.First());

        var cantidadPorIndice = cantidades
            .GroupBy(c => ResolverIndiceTramoDesdeParametro(c.Parametro))
            .ToDictionary(g => g.Key, g => g.First());

        var indices = monetarioPorIndice.Keys
            .Union(cantidadPorIndice.Keys)
            .OrderBy(i => i)
            .ToList();

        var resultado = new List<IncentivoParametroMetaTramoPareadoDto>(indices.Count);
        foreach (var indice in indices)
        {
            resultado.Add(new IncentivoParametroMetaTramoPareadoDto
            {
                IndiceTramo = indice,
                ValorMonetario = monetarioPorIndice.TryGetValue(indice, out var m) ? m : null,
                CantidadPuntos = cantidadPorIndice.TryGetValue(indice, out var c) ? c : null
            });
        }

        return resultado;
    }
}
