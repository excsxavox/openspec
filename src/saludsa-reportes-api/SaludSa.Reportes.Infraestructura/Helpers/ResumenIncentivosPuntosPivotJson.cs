using System.Globalization;
using System.Text.Json;
using Reportes.Infraestructura.Exportacion.Excel;

namespace Reportes.Infraestructura.Helpers;

/// <summary>
/// Parseo JSON y agregación pivot por vendedor/mes para el Excel de resumen internacional.
/// </summary>
internal static class ResumenIncentivosPuntosPivotJson
{
    internal static List<JsonElement> ExtraerElementosArregloDatos(JsonElement root)
    {
        JsonElement array;
        if (root.ValueKind == JsonValueKind.Array)
            array = root;
        else if (root.ValueKind == JsonValueKind.Object &&
                 TryGetPropertyInsensitive(root, IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.Datos, out var d) &&
                 d.ValueKind == JsonValueKind.Array)
            array = d;
        else
            throw new ArgumentException(IncentivosPuntosExportacionJsonConstantes.MensajeJsonSinArreglo);

        var lista = new List<JsonElement>();
        foreach (var item in array.EnumerateArray())
            lista.Add(item);
        return lista;
    }

    internal static List<(int Anio, int Mes)> CalcularMesesParaColumnas(
        IReadOnlyList<JsonElement> filas,
        DateTime? fechaInicio,
        DateTime? fechaFin)
    {
        if (fechaInicio.HasValue && fechaFin.HasValue)
        {
            var desde = CrearPrimerDiaDelMesUnspecified(fechaInicio.Value.Year, fechaInicio.Value.Month);
            var hasta = CrearPrimerDiaDelMesUnspecified(fechaFin.Value.Year, fechaFin.Value.Month);
            var list = new List<(int, int)>();
            for (var d = desde; d <= hasta; d = d.AddMonths(1))
                list.Add((d.Year, d.Month));
            return list;
        }

        var set = new SortedSet<(int Y, int M)>();
        foreach (var el in filas)
        {
            if (TryGetInt(el, IncentivosPuntosExportacionJsonConstantes.ResumenPorMes.Anio, out var y) &&
                TryGetInt(el, IncentivosPuntosExportacionJsonConstantes.ResumenPorMes.Mes, out var m))
                set.Add((y, m));
        }

        return set.Select(x => (x.Y, x.M)).ToList();
    }

    internal static List<FilaPivotResumenIncentivosPuntos> ConstruirFilasPivot(
        IReadOnlyList<JsonElement> filas,
        IReadOnlyList<(int Anio, int Mes)> meses)
    {
        var porVendedor = new Dictionary<string, AgregadoVendedor>(StringComparer.OrdinalIgnoreCase);
        foreach (var el in filas)
            AcumularElementoJsonEnAgregadoPorVendedor(el, porVendedor);

        var agregadosOrdenados = porVendedor
            .OrderBy(x => x.Value.Nombre, StringComparer.OrdinalIgnoreCase)
            .Select(kv => kv.Value);

        var resultado = new List<FilaPivotResumenIncentivosPuntos>();
        foreach (var agg in agregadosOrdenados)
            resultado.Add(CrearFilaPivotDesdeAgregado(agg, meses));

        return resultado;
    }

    private static DateTime CrearPrimerDiaDelMesUnspecified(int año, int mes) =>
        new(año, mes, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private static void AcumularElementoJsonEnAgregadoPorVendedor(
        JsonElement el,
        Dictionary<string, AgregadoVendedor> porVendedor)
    {
        var idV = ObtenerTextoFlexible(el, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.IdVendedor) ?? string.Empty;
        if (string.IsNullOrEmpty(idV))
            return;

        if (!TryGetInt(el, IncentivosPuntosExportacionJsonConstantes.ResumenPorMes.Anio, out var anio) ||
            !TryGetInt(el, IncentivosPuntosExportacionJsonConstantes.ResumenPorMes.Mes, out var mes))
            return;

        var comision = ObtenerDecimal(el, IncentivosPuntosExportacionJsonConstantes.ResumenPorMes.Comision);
        if (!porVendedor.TryGetValue(idV, out var agg))
        {
            agg = new AgregadoVendedor();
            porVendedor[idV] = agg;
        }

        var clave = (anio, mes);
        agg.ComisionesPorMes.TryGetValue(clave, out var acum);
        agg.ComisionesPorMes[clave] = acum + comision;

        ActualizarMetadatosAgregadoDesdeFilaJson(el, agg);
    }

    private static void ActualizarMetadatosAgregadoDesdeFilaJson(JsonElement el, AgregadoVendedor agg)
    {
        if (string.IsNullOrEmpty(agg.Identificacion))
        {
            agg.Identificacion = ObtenerTextoFlexible(el, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.Identificacion) ?? string.Empty;
        }

        if (string.IsNullOrEmpty(agg.Nombre))
        {
            agg.Nombre = ObtenerCadena(el, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.NombreCompleto) ?? string.Empty;
        }

        var perfilNombre = ObtenerCadena(el, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.NombrePerfil);
        if (!string.IsNullOrWhiteSpace(perfilNombre))
            agg.Perfil = perfilNombre;

        var agencia = ObtenerCadena(el, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.Agencia);
        if (!string.IsNullOrWhiteSpace(agencia))
            agg.Agencia = agencia;
    }

    private static FilaPivotResumenIncentivosPuntos CrearFilaPivotDesdeAgregado(
        AgregadoVendedor agg,
        IReadOnlyList<(int Anio, int Mes)> meses)
    {
        var dict = new Dictionary<(int Anio, int Mes), decimal>();
        decimal total = 0;
        foreach (var (y, m) in meses)
        {
            var clave = (y, m);
            agg.ComisionesPorMes.TryGetValue(clave, out var v);
            dict[clave] = v;
            total += v;
        }

        return new FilaPivotResumenIncentivosPuntos(
            agg.Identificacion,
            agg.Nombre,
            agg.Perfil,
            agg.Agencia,
            dict,
            total);
    }

    private sealed class AgregadoVendedor
    {
        public string Identificacion { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Perfil { get; set; } = string.Empty;
        public string Agencia { get; set; } = string.Empty;
        public Dictionary<(int Anio, int Mes), decimal> ComisionesPorMes { get; } = new();
    }

    private static string? ObtenerCadena(JsonElement el, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (TryGetPropertyInsensitive(el, n, out var p) && p.ValueKind == JsonValueKind.String)
                return p.GetString();
        }

        return null;
    }

    private static string? ObtenerTextoFlexible(JsonElement el, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (!TryGetPropertyInsensitive(el, n, out var p))
                continue;
            if (p.ValueKind == JsonValueKind.String)
                return p.GetString();
            if (p.ValueKind == JsonValueKind.Number)
                return p.GetRawText();
        }

        return null;
    }

    private static bool TryGetInt(JsonElement el, string nombre, out int valor)
    {
        valor = 0;
        if (!TryGetPropertyInsensitive(el, nombre, out var p))
            return false;
        if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var i))
        {
            valor = i;
            return true;
        }

        if (p.ValueKind == JsonValueKind.String && int.TryParse(p.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var j))
        {
            valor = j;
            return true;
        }

        return false;
    }

    private static decimal ObtenerDecimal(JsonElement el, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (!TryGetPropertyInsensitive(el, n, out var p))
                continue;
            if (p.ValueKind == JsonValueKind.Number && p.TryGetDecimal(out var d))
                return d;
            if (p.ValueKind == JsonValueKind.String &&
                decimal.TryParse(p.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var ds))
                return ds;
        }

        return 0;
    }

    private static bool TryGetPropertyInsensitive(JsonElement el, string name, out JsonElement value)
    {
        value = default;
        if (el.ValueKind != JsonValueKind.Object)
            return false;

        foreach (var prop in el.EnumerateObject())
        {
            if (!string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                continue;
            value = prop.Value;
            return true;
        }

        return false;
    }
}
