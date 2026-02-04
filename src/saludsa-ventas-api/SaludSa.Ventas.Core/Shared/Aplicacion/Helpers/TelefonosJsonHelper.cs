using System.Text.Json;

namespace SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

/// <summary>
/// Helper para parsear el campo Telefonos del contacto.
/// Soporta: array [{"IdCatTipoTelefono": "guid", "numero": "", "orden": 1}, ...],
/// objeto legacy {"telefono1": {...}, "telefono2": {...}, "telefono3": {...}} y string simple.
/// </summary>
public static class TelefonosJsonHelper
{
    /// <summary>
    /// Parsea el JSON de teléfonos y extrae los valores de telefono1, telefono2, telefono3
    /// </summary>
    /// <param name="telefonosJson">JSON string desde contacto.Telefonos (ej: {"telefono1": "0991234567", "telefono2": "042345678", "telefono3": null})</param>
    /// <returns>Tupla con (Telefono1, Telefono2, Telefono3) o null si el JSON es inválido</returns>
    public static (string? Telefono1, string? Telefono2, string? Telefono3) ParsearTelefonos(string? telefonosJson)
    {
        if (string.IsNullOrWhiteSpace(telefonosJson))
        {
            return (null, null, null);
        }

        var trimmed = telefonosJson.Trim();

        // Formato array: [{"IdCatTipoTelefono": "guid", "numero": "", "orden": 1}, ...]
        if (trimmed.StartsWith('['))
        {
            return ParsearTelefonosArray(trimmed);
        }

        // Si no es JSON (no empieza con {), tratar como string simple (compatibilidad hacia atrás)
        if (!trimmed.StartsWith('{'))
        {
            return ParsearTelefonosStringSimple(trimmed);
        }

        return ParsearTelefonosJson(trimmed);
    }

    /// <summary>
    /// Parsea teléfonos desde un array JSON con formato [{ IdCatTipoTelefono, numero, orden }, ...].
    /// Ordena por "orden" y devuelve los tres primeros números.
    /// </summary>
    private static (string? Telefono1, string? Telefono2, string? Telefono3) ParsearTelefonosArray(string trimmed) =>
        ParsearConManejoErrores(trimmed, ParsearTelefonosArrayCore);

    private static (string? Telefono1, string? Telefono2, string? Telefono3) ParsearTelefonosArrayCore(string trimmed)
    {
        using var doc = JsonDocument.Parse(trimmed);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Array)
        {
            return (null, null, null);
        }

        var list = new List<(int Orden, string Numero)>();
        var fallbackIndex = 0;
        foreach (var element in root.EnumerateArray())
        {
            var parsed = TryParseArrayElement(element, ref fallbackIndex);
            if (parsed.HasValue)
            {
                list.Add(parsed.Value);
            }
        }

        var ordenados = list.OrderBy(x => x.Orden).Select(x => x.Numero).ToList();
        return BuildTelefonosTuple(ordenados);
    }

    /// <summary>
    /// Intenta parsear un elemento del array de teléfonos; devuelve (Orden, Numero) o null si no es válido.
    /// </summary>
    private static (int Orden, string Numero)? TryParseArrayElement(JsonElement element, ref int fallbackIndex)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!element.TryGetProperty("numero", out var numeroProp) || numeroProp.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var numero = LimpiarTelefono(numeroProp.GetString());
        if (string.IsNullOrWhiteSpace(numero))
        {
            return null;
        }

        var orden = element.TryGetProperty("orden", out var ordenProp) && ordenProp.ValueKind == JsonValueKind.Number
            ? ordenProp.GetInt32()
            : ++fallbackIndex;

        return (orden, numero);
    }

    /// <summary>
    /// Construye la tupla (Telefono1, Telefono2, Telefono3) desde una lista ordenada.
    /// </summary>
    private static (string? Telefono1, string? Telefono2, string? Telefono3) BuildTelefonosTuple(List<string> ordenados)
    {
        return (
            GetAt(ordenados, 0),
            GetAt(ordenados, 1),
            GetAt(ordenados, 2));
    }

    private static string? GetAt(List<string> list, int index) =>
        list.Count > index ? list[index] : null;

    /// <summary>
    /// Parsea teléfonos desde un string simple separado por punto y coma (compatibilidad hacia atrás)
    /// </summary>
    private static (string? Telefono1, string? Telefono2, string? Telefono3) ParsearTelefonosStringSimple(string telefonosString)
    {
        var telefonos = telefonosString.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .ToList();
        return BuildTelefonosTuple(telefonos);
    }

    /// <summary>
    /// Parsea teléfonos desde un JSON string (formato objeto legacy).
    /// </summary>
    private static (string? Telefono1, string? Telefono2, string? Telefono3) ParsearTelefonosJson(string trimmed) =>
        ParsearConManejoErrores(trimmed, ParsearTelefonosJsonCore);

    private static (string? Telefono1, string? Telefono2, string? Telefono3) ParsearTelefonosJsonCore(string trimmed)
    {
        using var doc = JsonDocument.Parse(trimmed);
        var root = doc.RootElement;
        var telefono1 = ObtenerTelefonoDesdeJson(root, "telefono1", "Telefono1", "telefono", "Telefono");
        var telefono2 = ObtenerTelefonoDesdeJson(root, "telefono2", "Telefono2");
        var telefono3 = ObtenerTelefonoDesdeJson(root, "telefono3", "Telefono3");
        return (LimpiarTelefono(telefono1), LimpiarTelefono(telefono2), LimpiarTelefono(telefono3));
    }

    /// <summary>
    /// Ejecuta el parse de teléfonos y centraliza el manejo de excepciones (retorno nulo en error).
    /// </summary>
    private static (string? Telefono1, string? Telefono2, string? Telefono3) ParsearConManejoErrores(
        string trimmed,
        Func<string, (string? Telefono1, string? Telefono2, string? Telefono3)> parseCore)
    {
        try
        {
            return parseCore(trimmed);
        }
        catch (JsonException)
        {
            return (null, null, null);
        }
        catch (Exception)
        {
            return (null, null, null);
        }
    }

    /// <summary>
    /// Obtiene un teléfono desde el JSON root element buscando por múltiples nombres de propiedad posibles
    /// Soporta tanto formato string simple como objeto con tipoTelefono y numero
    /// </summary>
    private static string? ObtenerTelefonoDesdeJson(JsonElement root, params string[] nombresPropiedad)
    {
        foreach (var nombre in nombresPropiedad)
        {
            if (!root.TryGetProperty(nombre, out var prop))
            {
                continue;
            }

            var telefono = ExtraerTelefonoDePropiedad(prop);
            if (telefono != null)
            {
                return telefono;
            }
        }

        return null;
    }

    /// <summary>
    /// Extrae el número de teléfono de una propiedad JSON
    /// </summary>
    private static string? ExtraerTelefonoDePropiedad(JsonElement prop)
    {
        return prop.ValueKind switch
        {
            JsonValueKind.Null => null,
            JsonValueKind.Object => ExtraerTelefonoDeObjeto(prop),
            JsonValueKind.String => prop.GetString(),
            _ => null
        };
    }

    /// <summary>
    /// Extrae el número de teléfono de un objeto JSON
    /// </summary>
    private static string? ExtraerTelefonoDeObjeto(JsonElement prop)
    {
        if (prop.TryGetProperty("numero", out var numeroProp) && numeroProp.ValueKind == JsonValueKind.String)
        {
            return numeroProp.GetString();
        }
        // Si no tiene "numero", intentar como string simple (compatibilidad)
        return prop.GetString();
    }

    /// <summary>
    /// Limpia un teléfono (trim y convierte null si está vacío)
    /// </summary>
    private static string? LimpiarTelefono(string? telefono)
    {
        return string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim();
    }

    /// <summary>
    /// Obtiene el primer teléfono disponible (telefono1, telefono2 o telefono3 en ese orden)
    /// </summary>
    public static string? ObtenerPrimerTelefono(string? telefonosJson)
    {
        var (telefono1, telefono2, telefono3) = ParsearTelefonos(telefonosJson);
        return telefono1 ?? telefono2 ?? telefono3;
    }

    /// <summary>
    /// Obtiene todos los teléfonos como una lista (excluyendo nulls)
    /// </summary>
    public static List<string> ObtenerTodosTelefonos(string? telefonosJson)
    {
        var (telefono1, telefono2, telefono3) = ParsearTelefonos(telefonosJson);
        var telefonos = new List<string>();

        if (!string.IsNullOrWhiteSpace(telefono1))
            telefonos.Add(telefono1);
        if (!string.IsNullOrWhiteSpace(telefono2))
            telefonos.Add(telefono2);
        if (!string.IsNullOrWhiteSpace(telefono3))
            telefonos.Add(telefono3);

        return telefonos;
    }
}
