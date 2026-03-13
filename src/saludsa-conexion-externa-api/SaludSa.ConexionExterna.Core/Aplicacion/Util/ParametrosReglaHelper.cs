using System.Text.Json;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Util;

/// <summary>
/// Helper para obtener valores numéricos del diccionario ParametrosRegla.
/// Soporta valores JsonElement, decimal, int, long, double y string parseable.
/// </summary>
public static class ParametrosReglaHelper
{
    /// <summary>
    /// Obtiene el valor decimal asociado a la clave en ParametrosRegla (comparación insensible a mayúsculas).
    /// </summary>
    public static decimal ObtenerDecimal(
        IReadOnlyDictionary<string, object?>? parametrosRegla,
        string clave)
    {
        if (parametrosRegla == null || string.IsNullOrWhiteSpace(clave))
            return 0;

        var key = parametrosRegla.Keys.FirstOrDefault(
            k => string.Equals(k, clave, StringComparison.OrdinalIgnoreCase));
        if (key == null || !parametrosRegla.TryGetValue(key, out var val) || val == null)
            return 0;

        return ValorADecimal(val);
    }

    private static decimal ValorADecimal(object val)
    {
        if (val is decimal d) return d;
        if (val is int i) return i;
        if (val is long l) return l;
        if (val is double db) return (decimal)db;
        if (val is float f) return (decimal)f;
        if (val is string s && decimal.TryParse(
            s,
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out var parsed))
            return parsed;
        if (val is JsonElement je)
            return JsonElementADecimal(je);
        return 0;
    }

    private static decimal JsonElementADecimal(JsonElement je)
    {
        if (je.ValueKind == JsonValueKind.Number && je.TryGetDecimal(out var jd))
            return jd;
        if (je.ValueKind == JsonValueKind.Number && je.TryGetInt64(out var jl))
            return jl;
        if (je.ValueKind == JsonValueKind.String && decimal.TryParse(
            je.GetString(),
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out var js))
            return js;
        return 0;
    }
}
