using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

/// <summary>
/// Helper para parsear el campo Telefonos que ahora contiene un JSON con propiedades telefono1, telefono2, telefono3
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

        // Si no es JSON (no empieza con {), tratar como string simple (compatibilidad hacia atrás)
        if (!trimmed.StartsWith('{'))
        {
            return ParsearTelefonosStringSimple(trimmed);
        }

        return ParsearTelefonosJson(trimmed, telefonosJson, logger);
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
            if (root.TryGetProperty(nombre, out var prop))
            {
                // Si el valor es null, retornar null
                if (prop.ValueKind == JsonValueKind.Null)
                {
                    return null;
                }

                // Si es un objeto, extraer el campo "numero"
                if (prop.ValueKind == JsonValueKind.Object)
                {
                    if (prop.TryGetProperty("numero", out var numeroProp) && numeroProp.ValueKind == JsonValueKind.String)
                    {
                        return numeroProp.GetString();
                    }
                    // Si no tiene "numero", intentar como string simple (compatibilidad)
                    return prop.GetString();
                }

                // Si es un string, retornarlo directamente
                if (prop.ValueKind == JsonValueKind.String)
                {
                    return prop.GetString();
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Obtiene el tipo de teléfono desde el JSON root element
    /// </summary>
    private static string? ObtenerTipoTelefonoDesdeJson(JsonElement root, params string[] nombresPropiedad)
    {
        foreach (var nombre in nombresPropiedad)
        {
            if (root.TryGetProperty(nombre, out var prop))
            {
                // Si el valor es null, retornar null
                if (prop.ValueKind == JsonValueKind.Null)
                {
                    return null;
                }

                // Si es un objeto, extraer el campo "tipoTelefono"
                if (prop.ValueKind == JsonValueKind.Object)
                {
                    if (prop.TryGetProperty("tipoTelefono", out var tipoProp) && tipoProp.ValueKind == JsonValueKind.String)
                    {
                        return tipoProp.GetString();
                    }
                }
            }
        }

        return null;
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
