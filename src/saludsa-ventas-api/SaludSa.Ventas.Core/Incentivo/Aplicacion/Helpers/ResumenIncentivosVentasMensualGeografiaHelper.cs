namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Ciudad y departamento del resumen mensual: jerarquía recursiva <c>Lugar</c> y, auxiliar, resolución histórica por ruta de zona.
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

    /// <summary>
    /// Departamento: nombre del lugar de la venta. Ciudad: nombre del lugar padre (<c>IdLugarPadre</c>) en la jerarquía recursiva de Usuarios.
    /// </summary>
    /// <param name="idsLugarVentasDistintosOrdenados">Identificadores de lugar en ventas del periodo (una fila de usuario).</param>
    /// <param name="detalleLugarVentaPorId">Nombre e id de padre devueltos por Usuarios para cada lugar de venta.</param>
    /// <param name="nombresLugarPorId">Nombre por id de lugar (venta y padres) para resolver el padre.</param>
    /// <param name="separadorMultiLugar">Separador si hay varios lugares distintos en la fila.</param>
    public static (string Ciudad, string Departamento) ResolverCiudadDepartamentoDesdeJerarquiaLugaresVentas(
        IEnumerable<Guid> idsLugarVentasDistintosOrdenados,
        IReadOnlyDictionary<Guid, (string NombreLugar, Guid? IdLugarPadre)> detalleLugarVentaPorId,
        IReadOnlyDictionary<Guid, string> nombresLugarPorId,
        string separadorMultiLugar)
    {
        ArgumentNullException.ThrowIfNull(idsLugarVentasDistintosOrdenados);
        ArgumentNullException.ThrowIfNull(detalleLugarVentaPorId);
        ArgumentNullException.ThrowIfNull(nombresLugarPorId);
        ArgumentNullException.ThrowIfNull(separadorMultiLugar);

        var ciudades = new List<string>();
        var departamentos = new List<string>();

        foreach (var idLugar in idsLugarVentasDistintosOrdenados)
            AcumularCiudadDepartamentoPorLugar(idLugar, detalleLugarVentaPorId, nombresLugarPorId, ciudades, departamentos);

        return (
            ConcatenarTextosOrdenados(ciudades, separadorMultiLugar),
            ConcatenarTextosOrdenados(departamentos, separadorMultiLugar));
    }

    private static void AcumularCiudadDepartamentoPorLugar(
        Guid idLugar,
        IReadOnlyDictionary<Guid, (string NombreLugar, Guid? IdLugarPadre)> detalleLugarVentaPorId,
        IReadOnlyDictionary<Guid, string> nombresLugarPorId,
        List<string> ciudades,
        List<string> departamentos)
    {
        if (idLugar == Guid.Empty)
            return;

        if (detalleLugarVentaPorId.TryGetValue(idLugar, out var detalle))
        {
            var nombreLugar = string.IsNullOrWhiteSpace(detalle.NombreLugar)
                ? null
                : detalle.NombreLugar.Trim();
            if (nombreLugar is { Length: > 0 })
                departamentos.Add(nombreLugar);

            if (detalle.IdLugarPadre is { } idPadre
                && idPadre != Guid.Empty
                && nombresLugarPorId.TryGetValue(idPadre, out var nombrePadre)
                && !string.IsNullOrWhiteSpace(nombrePadre))
                ciudades.Add(nombrePadre.Trim());
            return;
        }

        if (nombresLugarPorId.TryGetValue(idLugar, out var soloNombre) && !string.IsNullOrWhiteSpace(soloNombre))
            departamentos.Add(soloNombre.Trim());
    }
}
