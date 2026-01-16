using System.Text.Json;

namespace SaludSa.Catalogos.Infraestructura.Mapping;

/// <summary>
/// Clase base compartida para convertidores de JsonElement a DTOs
/// Contiene métodos comunes para reducir duplicación y complejidad
/// </summary>
internal static class ConvertidorJsonElementBase
{
    /// <summary>
    /// Obtiene un valor long desde un JsonElement, manejando tanto int64 como double
    /// </summary>
    public static long? ObtenerValorLong(JsonElement elemento)
    {
        if (elemento.ValueKind != JsonValueKind.Number)
            return null;

        if (elemento.TryGetInt64(out var longValue))
            return longValue;

        if (elemento.TryGetDouble(out var doubleValue))
            return (long)doubleValue;

        return null;
    }

    /// <summary>
    /// Obtiene el tipo de cliente permitido desde el código de tipo de plan
    /// </summary>
    public static string? ObtenerTipoClientePermitido(JsonElement origen)
    {
        if (!origen.TryGetProperty("plan_product_type_code", out var typeCode))
            return null;

        var code = typeCode.GetString();
        return code switch
        {
            "P" => "NATURAL",
            "B" => "JURIDICO",
            _ => null
        };
    }

    /// <summary>
    /// Construye el diccionario de metadata desde el JsonElement
    /// </summary>
    public static Dictionary<string, object> ObtenerMetadata(JsonElement origen)
    {
        var metadata = new Dictionary<string, object>();

        if (origen.TryGetProperty("plan_product_type_name", out var typeName))
        {
            var typeNameStr = typeName.GetString();
            if (!string.IsNullOrEmpty(typeNameStr))
            {
                metadata["tipoProducto"] = typeNameStr;
            }
        }

        if (origen.TryGetProperty("is_digitalization_required", out var requiresDigit) &&
            requiresDigit.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            metadata["requiereDigitalizacion"] = requiresDigit.GetBoolean();
        }

        return metadata;
    }

    /// <summary>
    /// Obtiene el nombre de un plan desde el JsonElement con fallback
    /// </summary>
    public static string ObtenerNombrePlan(JsonElement origen, long planId, string nombrePropiedad = "plan_name")
    {
        if (origen.TryGetProperty(nombrePropiedad, out var planName))
        {
            return planName.GetString() ?? $"Plan {planId}";
        }
        return "Plan sin nombre";
    }

    /// <summary>
    /// Obtiene un ID y nombre de una entidad relacionada desde el JsonElement
    /// </summary>
    public static (long id, string? nombre) ObtenerDatosRelacionados(
        JsonElement origen,
        string idPropertyName,
        string nombrePropertyName)
    {
        long id = 0;
        if (origen.TryGetProperty(idPropertyName, out var idProp))
        {
            var idValue = ObtenerValorLong(idProp);
            if (idValue.HasValue)
            {
                id = idValue.Value;
            }
        }

        string? nombre = null;
        if (origen.TryGetProperty(nombrePropertyName, out var nombreProp))
        {
            nombre = nombreProp.GetString();
        }

        return (id, nombre);
    }
}
