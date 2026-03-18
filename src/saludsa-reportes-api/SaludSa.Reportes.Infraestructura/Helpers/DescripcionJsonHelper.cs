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

                object? valorConvertido = valor.ValueKind switch
                {
                    JsonValueKind.String => valor.GetString(),
                    JsonValueKind.Number => valor.TryGetInt32(out var intVal) ? intVal : (object)valor.GetDouble(),
                    JsonValueKind.True => true,
                    JsonValueKind.False => false,
                    JsonValueKind.Null => null,
                    _ => valor.GetRawText()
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

            // Extraer todos los valores string no vacíos de las propiedades
            var valoresZonificacion = root.EnumerateObject()
                .Select(propiedad => propiedad.Value)
                .Where(valor => valor.ValueKind == JsonValueKind.String)
                .Select(valor => valor.GetString())
                .Where(valorString => !string.IsNullOrWhiteSpace(valorString))
                .ToList();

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

    /// <summary>
    /// Claves alternativas para región (según estructura de ID_JSON/DESCRIPCION_JSON en Fabric).
    /// </summary>
    private static readonly string[] ClavesRegion = { "region", "provincia" };

    /// <summary>
    /// Claves alternativas para zona (según estructura de ID_JSON/DESCRIPCION_JSON en Fabric).
    /// </summary>
    private static readonly string[] ClavesZona = { "zona", "ciudad", "sucursal", "zona/sucursal", "zona_sucursal" };

    /// <summary>
    /// Clave para agencia en el JSON de zonificación.
    /// </summary>
    private const string ClaveAgencia = "agencia";

    /// <summary>
    /// Extrae región, zona y agencia desde un diccionario de campos dinámicos parseado.
    /// Soporta múltiples estructuras de JSON (region/zona/agencia, provincia/ciudad/agencia, zona/sucursal/agencia).
    /// No lanza excepciones: retorna null para claves ausentes o valores vacíos.
    /// </summary>
    /// <param name="camposDinamicos">Diccionario parseado desde DESCRIPCION_JSON (puede ser null).</param>
    /// <returns>Tupla (region, zona, agencia) con valores string o null.</returns>
    public static (string? Region, string? Zona, string? Agencia) ExtraerZonificacion(Dictionary<string, object>? camposDinamicos)
    {
        if (camposDinamicos == null)
            return (null, null, null);

        return (
            ObtenerPrimerValorNoVacio(camposDinamicos, ClavesRegion),
            ObtenerPrimerValorNoVacio(camposDinamicos, ClavesZona),
            ObtenerPrimerValorNoVacio(camposDinamicos, new[] { ClaveAgencia }));
    }

    /// <summary>
    /// Busca el primer valor no vacío entre las claves indicadas (case-insensitive).
    /// </summary>
    private static string? ObtenerPrimerValorNoVacio(Dictionary<string, object> campos, string[] claves)
    {
        foreach (var clave in claves)
        {
            if (campos.TryGetValue(clave, out var val))
            {
                var str = val?.ToString();
                if (!string.IsNullOrWhiteSpace(str))
                    return str.Trim();
            }
        }
        return null;
    }
}
