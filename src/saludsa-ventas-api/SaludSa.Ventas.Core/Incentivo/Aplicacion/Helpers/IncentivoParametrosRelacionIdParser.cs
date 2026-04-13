using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Interpreta <see cref="ParametroIncentivoDto.RelacionId"/> como uno o varios enteros separados por coma
/// (p. ej. productos incluidos en una agrupación o claves de filas <c>PUNTO</c>).
/// </summary>
public static class IncentivoParametrosRelacionIdParser
{
    /// <summary>
    /// Obtiene los ids numéricos positivos presentes en <paramref name="relacionId"/> (separador coma).
    /// </summary>
    public static HashSet<int> ObtenerIdsNumericosRelacionId(string? relacionId)
    {
        var set = new HashSet<int>();
        if (string.IsNullOrWhiteSpace(relacionId))
        {
            return set;
        }

        foreach (var part in relacionId.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id > 0)
            {
                set.Add(id);
            }
        }

        return set;
    }
}
