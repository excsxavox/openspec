using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;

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
    /// <param name="logger">Logger opcional para registrar errores</param>
    /// <returns>Tupla con (Telefono1, Telefono2, Telefono3) o null si el JSON es inválido</returns>
    public static (string? Telefono1, string? Telefono2, string? Telefono3) ParsearTelefonos(
        string? telefonosJson,
        ILoggerPort? logger = null)
    {
        if (string.IsNullOrWhiteSpace(telefonosJson))
        {
            return (null, null, null);
        }

        var trimmed = telefonosJson.Trim();

        // Formato array: [{"IdCatTipoTelefono": "guid", "numero": "", "orden": 1}, ...]
        if (trimmed.StartsWith('['))
        {
            return ParsearTelefonosArray(trimmed, telefonosJson, logger);
        }

        // Si no es JSON (no empieza con {), tratar como string simple (compatibilidad hacia atrás)
        if (!trimmed.StartsWith('{'))
        {
            return ParsearTelefonosStringSimple(trimmed);
        }

        return ParsearTelefonosJson(trimmed, telefonosJson, logger);
    }

    /// <summary>
    /// Parsea teléfonos desde un array JSON con formato [{ IdCatTipoTelefono, numero, orden }, ...].
    /// Ordena por "orden" y devuelve los tres primeros números.
    /// </summary>
    private static (string? Telefono1, string? Telefono2, string? Telefono3) ParsearTelefonosArray(
        string trimmed,
        string? telefonosJsonOriginal,
        ILoggerPort? logger)
    {
        try
        {
            using var doc = JsonDocument.Parse(trimmed);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Array)
            {
                return (null, null, null);
            }

            var list = new List<(int Orden, string Numero)>();
            var index = 0;
            foreach (var element in root.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                string? numero = null;
                if (element.TryGetProperty("numero", out var numeroProp) && numeroProp.ValueKind == JsonValueKind.String)
                {
                    numero = LimpiarTelefono(numeroProp.GetString());
                }

                if (string.IsNullOrWhiteSpace(numero))
                {
                    continue;
                }

                var orden = 0;
                if (element.TryGetProperty("orden", out var ordenProp) && ordenProp.ValueKind == JsonValueKind.Number)
                {
                    orden = ordenProp.GetInt32();
                }
                else
                {
                    index++;
                    orden = index;
                }

                list.Add((orden, numero!));
            }

            var ordenados = list
                .OrderBy(x => x.Orden)
                .Select(x => x.Numero)
                .ToList();

            return (
                ordenados.Count > 0 ? ordenados[0] : null,
                ordenados.Count > 1 ? ordenados[1] : null,
                ordenados.Count > 2 ? ordenados[2] : null);
        }
        catch (JsonException ex)
        {
            logger?.Warning(
                "Error al parsear JSON de teléfonos (array)",
                new Dictionary<string, string>
                {
                    { "TelefonosJson", telefonosJsonOriginal ?? "null" },
                    { "Mensaje", ex.Message }
                });
            return (null, null, null);
        }
        catch (Exception ex)
        {
            logger?.Error(
                "Error inesperado al parsear JSON de teléfonos (array)",
                ex,
                new Dictionary<string, string>
                {
                    { "TelefonosJson", telefonosJsonOriginal ?? "null" },
                    { "Mensaje", ex.Message }
                });
            return (null, null, null);
        }
    }

    /// <summary>
    /// Parsea teléfonos desde un string simple separado por punto y coma (compatibilidad hacia atrás)
    /// </summary>
    private static (string? Telefono1, string? Telefono2, string? Telefono3) ParsearTelefonosStringSimple(string telefonosString)
    {
        var telefonos = telefonosString.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .ToList();

        return (
            telefonos.Count > 0 ? telefonos[0] : null,
            telefonos.Count > 1 ? telefonos[1] : null,
            telefonos.Count > 2 ? telefonos[2] : null
        );
    }

    /// <summary>
    /// Parsea teléfonos desde un JSON string
    /// </summary>
    private static (string? Telefono1, string? Telefono2, string? Telefono3) ParsearTelefonosJson(
        string trimmed,
        string? telefonosJsonOriginal,
        ILoggerPort? logger)
    {
        try
        {
            using var doc = JsonDocument.Parse(trimmed);
            var root = doc.RootElement;

            var telefono1 = ObtenerTelefonoDesdeJson(root, "telefono1", "Telefono1", "telefono", "Telefono");
            var telefono2 = ObtenerTelefonoDesdeJson(root, "telefono2", "Telefono2");
            var telefono3 = ObtenerTelefonoDesdeJson(root, "telefono3", "Telefono3");

            return (LimpiarTelefono(telefono1), LimpiarTelefono(telefono2), LimpiarTelefono(telefono3));
        }
        catch (JsonException ex)
        {
            logger?.Warning(
                "Error al parsear JSON de teléfonos",
                new Dictionary<string, string>
                {
                    { "TelefonosJson", telefonosJsonOriginal ?? "null" },
                    { "Mensaje", ex.Message }
                });
            return (null, null, null);
        }
        catch (Exception ex)
        {
            logger?.Error(
                "Error inesperado al parsear JSON de teléfonos",
                ex,
                new Dictionary<string, string>
                {
                    { "TelefonosJson", telefonosJsonOriginal ?? "null" },
                    { "Mensaje", ex.Message }
                });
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
    public static string? ObtenerPrimerTelefono(string? telefonosJson, ILoggerPort? logger = null)
    {
        var (telefono1, telefono2, telefono3) = ParsearTelefonos(telefonosJson, logger);
        return telefono1 ?? telefono2 ?? telefono3;
    }

    /// <summary>
    /// Obtiene todos los teléfonos como una lista (excluyendo nulls)
    /// </summary>
    public static List<string> ObtenerTodosTelefonos(string? telefonosJson, ILoggerPort? logger = null)
    {
        var (telefono1, telefono2, telefono3) = ParsearTelefonos(telefonosJson, logger);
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
