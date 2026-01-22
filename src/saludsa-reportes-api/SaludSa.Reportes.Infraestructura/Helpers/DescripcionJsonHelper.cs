using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Reportes.Infraestructura.Helpers;

/// <summary>
/// Helper para parsear el campo DESCRIPCION_JSON y agregar sus propiedades como campos dinámicos a los DTOs
/// </summary>
public static class DescripcionJsonHelper
{
    /// <summary>
    /// Parsea el JSON de DESCRIPCION_JSON y retorna un diccionario con las propiedades como campos individuales
    /// </summary>
    /// <param name="descripcionJson">JSON string desde DESCRIPCION_JSON (ej: {"region": "REGION 01", "zona": "ZONA SUR"})</param>
    /// <param name="logger">Logger opcional para registrar errores</param>
    /// <returns>Diccionario con las propiedades parseadas, o null si el JSON es inválido o vacío</returns>
    public static Dictionary<string, object>? ParsearCamposDinamicos(string? descripcionJson, ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(descripcionJson))
        {
            return null;
        }

        var trimmed = descripcionJson.Trim();
        
        // Verificar que sea JSON válido (debe empezar con {)
        if (!trimmed.StartsWith('{'))
        {
            logger?.LogWarning("DESCRIPCION_JSON no es un JSON válido (no empieza con {{): {Json}", descripcionJson);
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(descripcionJson);
            var root = doc.RootElement;

            var camposDinamicos = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            foreach (var propiedad in root.EnumerateObject())
            {
                var nombreCampo = propiedad.Name;
                var valor = propiedad.Value;

                // Convertir el valor según su tipo
                object? valorConvertido = valor.ValueKind switch
                {
                    JsonValueKind.String => valor.GetString(),
                    JsonValueKind.Number => valor.TryGetInt32(out var intVal) ? intVal : (object)valor.GetDouble(),
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    JsonValueKind.Null => null,
                    _ => valor.GetRawText() // Para arrays u objetos anidados, mantener como string
                };

                if (valorConvertido != null)
                {
                    camposDinamicos[nombreCampo] = valorConvertido;
                }
            }

            return camposDinamicos.Count > 0 ? camposDinamicos : null;
        }
        catch (JsonException ex)
        {
            logger?.LogError(ex, "Error al parsear DESCRIPCION_JSON: {Json}", descripcionJson);
            return null;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Error inesperado al parsear DESCRIPCION_JSON: {Json}", descripcionJson);
            return null;
        }
    }

    /// <summary>
    /// Concatena los valores de zonificación desde DESCRIPCION_JSON en un solo campo
    /// Formato: "REGION 04 SIERRA CENTRO / ZONA SIERRA CENTRO / 530 AG.ATAHUALPA"
    /// </summary>
    /// <param name="descripcionJson">JSON string desde DESCRIPCION_JSON (ej: {"region": "REGION 04 SIERRA CENTRO", "zona": "ZONA SIERRA CENTRO", "agencia": "530 AG.ATAHUALPA"})</param>
    /// <param name="logger">Logger opcional para registrar errores</param>
    /// <returns>String concatenado con " / " como separador, o null si el JSON es inválido o vacío</returns>
    public static string? ConcatenarZonificacion(string? descripcionJson, ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(descripcionJson))
        {
            return null;
        }

        var trimmed = descripcionJson.Trim();
        
        // Verificar que sea JSON válido (debe empezar con {)
        if (!trimmed.StartsWith('{'))
        {
            logger?.LogWarning("DESCRIPCION_JSON no es un JSON válido (no empieza con {{): {Json}", descripcionJson);
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(descripcionJson);
            var root = doc.RootElement;

            var valoresZonificacion = new List<string>();

            foreach (var propiedad in root.EnumerateObject())
            {
                var valor = propiedad.Value;

                // Solo tomar valores string (las descripciones de zonificación son strings)
                if (valor.ValueKind == JsonValueKind.String)
                {
                    var valorString = valor.GetString();
                    if (!string.IsNullOrWhiteSpace(valorString))
                    {
                        valoresZonificacion.Add(valorString);
                    }
                }
            }

            return valoresZonificacion.Count > 0 
                ? string.Join(" / ", valoresZonificacion) 
                : null;
        }
        catch (JsonException ex)
        {
            logger?.LogError(ex, "Error al parsear DESCRIPCION_JSON para concatenar zonificación: {Json}", descripcionJson);
            return null;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Error inesperado al parsear DESCRIPCION_JSON para concatenar zonificación: {Json}", descripcionJson);
            return null;
        }
    }
}
