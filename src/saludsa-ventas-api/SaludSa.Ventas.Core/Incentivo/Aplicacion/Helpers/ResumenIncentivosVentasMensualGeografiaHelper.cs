namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Ciudad (padre) y departamento desde ruta de zona Usuarios.
/// </summary>
public static class ResumenIncentivosVentasMensualGeografiaHelper
{
    private const char SeparadorRuta = '>';
    private static readonly char[] SeparadoresSegmentosRuta = { '/', SeparadorRuta };

    /// <summary>
    /// Indica si la cadena parece una ruta técnica con GUIDs (p. ej. <c>/id1/id2</c>) frente a nombres con <c>&gt;</c>.
    /// </summary>
    public static bool RutaPareceContenerIdentificadoresZona(string? rutaJerarquia)
    {
        if (string.IsNullOrWhiteSpace(rutaJerarquia))
            return false;

        foreach (var segmento in rutaJerarquia.Split(SeparadoresSegmentosRuta, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (segmento.Length > 0 && Guid.TryParse(segmento, out _))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Extrae los GUID presentes como segmentos de ruta (separadores <c>/</c> o <c>&gt;</c>).
    /// </summary>
    public static List<Guid> ExtraerIdentificadoresZonaDesdeRuta(string? rutaJerarquia)
    {
        var resultado = new List<Guid>();
        if (string.IsNullOrWhiteSpace(rutaJerarquia))
            return resultado;

        foreach (var segmento in rutaJerarquia.Split(SeparadoresSegmentosRuta, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Guid.TryParse(segmento, out var id))
                resultado.Add(id);
        }

        return resultado;
    }

    /// <summary>
    /// Sustituye segmentos GUID por nombres de zona; el resto de segmentos se conserva. Une con <c> &gt; </c>.
    /// </summary>
    public static string NormalizarRutaZonaMostrandoNombres(
        string? rutaJerarquia,
        IReadOnlyDictionary<Guid, string> nombresZonaPorId)
    {
        if (string.IsNullOrWhiteSpace(rutaJerarquia))
            return string.Empty;

        if (!RutaPareceContenerIdentificadoresZona(rutaJerarquia))
            return rutaJerarquia.Trim();

        var partes = new List<string>();
        foreach (var segmento in rutaJerarquia.Split(SeparadoresSegmentosRuta, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (segmento.Length == 0)
                continue;

            if (Guid.TryParse(segmento, out var idZona))
            {
                if (nombresZonaPorId.TryGetValue(idZona, out var nombre) && !string.IsNullOrWhiteSpace(nombre))
                    partes.Add(nombre.Trim());
                else
                    partes.Add(segmento);
            }
            else
                partes.Add(segmento);
        }

        return partes.Count == 0 ? string.Empty : string.Join($" {SeparadorRuta} ", partes);
    }

    /// <summary>
    /// Resuelve ciudad y departamento; si la ruta trae GUIDs, usa <paramref name="nombresZonaPorId"/> para mostrar nombres.
    /// </summary>
    public static (string Ciudad, string Departamento) ResolverCiudadDepartamentoDesdeRutaConNombresZona(
        string? rutaJerarquia,
        string? nombreLugarFallback,
        IReadOnlyDictionary<Guid, string> nombresZonaPorId)
    {
        var rutaLegible = NormalizarRutaZonaMostrandoNombres(rutaJerarquia, nombresZonaPorId);
        return ResolverCiudadDepartamentoDesdeRuta(rutaLegible, nombreLugarFallback);
    }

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
