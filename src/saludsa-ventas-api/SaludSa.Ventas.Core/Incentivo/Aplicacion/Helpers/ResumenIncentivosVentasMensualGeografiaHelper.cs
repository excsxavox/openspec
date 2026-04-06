namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Ciudad (padre) y departamento desde ruta de zona Usuarios.
/// </summary>
public static class ResumenIncentivosVentasMensualGeografiaHelper
{
    private const char SeparadorRuta = '>';

    /// <summary>
    /// Penúltimo segmento = ciudad, último = departamento; sin ruta usa <paramref name="nombreDepartamentoFallback"/>.
    /// </summary>
    public static (string Ciudad, string Departamento) ResolverCiudadDepartamentoDesdeRuta(
        string? rutaJerarquia,
        string? nombreDepartamentoFallback)
    {
        if (string.IsNullOrWhiteSpace(rutaJerarquia))
        {
            var dep = string.IsNullOrWhiteSpace(nombreDepartamentoFallback) ? string.Empty : nombreDepartamentoFallback.Trim();
            return (string.Empty, dep);
        }

        var segmentos = rutaJerarquia
            .Split(SeparadorRuta, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => s.Length > 0)
            .ToList();

        if (segmentos.Count == 0)
        {
            var dep = string.IsNullOrWhiteSpace(nombreDepartamentoFallback) ? string.Empty : nombreDepartamentoFallback.Trim();
            return (string.Empty, dep);
        }

        if (segmentos.Count == 1)
            return (string.Empty, segmentos[0]);

        return (segmentos[^2], segmentos[^1]);
    }

    /// <summary>
    /// Une textos distintos ordenados (ordinal ignore case).
    /// </summary>
    public static string ConcatenarTextosOrdenados(IEnumerable<string> textos, string separador)
    {
        ArgumentNullException.ThrowIfNull(textos);
        ArgumentNullException.ThrowIfNull(separador);

        var distintos = textos
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return distintos.Count == 0 ? string.Empty : string.Join(separador, distintos);
    }
}
