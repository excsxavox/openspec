using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Convierte filas de DTOs de incentivos por puntos a diccionarios camelCase para el contrato histórico del reporte de incentivos.
/// </summary>
internal static class IncentivosPuntosReporteDiccionarioHelper
{
    private static readonly JsonSerializerOptions OpcionesCamelCase = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Serializa cada fila a JSON camelCase y la materializa como diccionario insensible a mayúsculas en claves de primer nivel.
    /// </summary>
    public static List<Dictionary<string, object?>> MaterializarFilas<T>(IReadOnlyList<T> filas)
    {
        var resultado = new List<Dictionary<string, object?>>(filas.Count);
        foreach (var fila in filas)
        {
            var elemento = JsonSerializer.SerializeToElement(fila, OpcionesCamelCase);
            var dict = JsonElementObjetoADiccionarioRaiz(elemento);
            if (dict != null)
                resultado.Add(dict);
        }

        return resultado;
    }

    private static Dictionary<string, object?>? JsonElementObjetoADiccionarioRaiz(JsonElement el)
    {
        if (el.ValueKind != JsonValueKind.Object)
            return null;

        var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in el.EnumerateObject())
            dict[prop.Name] = JsonElementAValor(prop.Value);

        return dict;
    }

    private static object? JsonElementAValor(JsonElement elemento)
    {
        return elemento.ValueKind switch
        {
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            JsonValueKind.String => elemento.GetString(),
            JsonValueKind.Number => elemento.TryGetDecimal(out var d) ? d : elemento.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Array => elemento.EnumerateArray().Select(JsonElementAValor).ToList(),
            JsonValueKind.Object => elemento.EnumerateObject()
                .ToDictionary(p => p.Name, p => JsonElementAValor(p.Value)),
            _ => elemento.GetRawText()
        };
    }
}
