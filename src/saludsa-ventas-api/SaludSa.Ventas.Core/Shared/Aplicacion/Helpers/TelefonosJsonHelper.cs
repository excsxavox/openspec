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
            // Si es un string simple separado por punto y coma, retornar el primero como Telefono1
            var telefonos = trimmed.Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Trim())
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .ToList();

            return (
                telefonos.Count > 0 ? telefonos[0] : null,
                telefonos.Count > 1 ? telefonos[1] : null,
                telefonos.Count > 2 ? telefonos[2] : null
            );
        }

        try
        {
            using var doc = JsonDocument.Parse(trimmed);
            var root = doc.RootElement;

            // Intentar obtener las propiedades (case-insensitive)
            string? telefono1 = null;
            string? telefono2 = null;
            string? telefono3 = null;

            // Buscar telefono1 (puede estar como "telefono1", "Telefono1", "telefono", etc.)
            if (root.TryGetProperty("telefono1", out var tel1Prop) || 
                root.TryGetProperty("Telefono1", out tel1Prop) ||
                root.TryGetProperty("telefono", out tel1Prop) ||
                root.TryGetProperty("Telefono", out tel1Prop))
            {
                telefono1 = tel1Prop.GetString();
            }

            // Buscar telefono2
            if (root.TryGetProperty("telefono2", out var tel2Prop) || 
                root.TryGetProperty("Telefono2", out tel2Prop))
            {
                telefono2 = tel2Prop.GetString();
            }

            // Buscar telefono3
            if (root.TryGetProperty("telefono3", out var tel3Prop) || 
                root.TryGetProperty("Telefono3", out tel3Prop))
            {
                telefono3 = tel3Prop.GetString();
            }

            // Limpiar valores vacíos o null
            telefono1 = string.IsNullOrWhiteSpace(telefono1) ? null : telefono1.Trim();
            telefono2 = string.IsNullOrWhiteSpace(telefono2) ? null : telefono2.Trim();
            telefono3 = string.IsNullOrWhiteSpace(telefono3) ? null : telefono3.Trim();

            return (telefono1, telefono2, telefono3);
        }
        catch (JsonException ex)
        {
            logger?.Warning(
                "Error al parsear JSON de teléfonos",
                new Dictionary<string, string>
                {
                    { "TelefonosJson", telefonosJson ?? "null" },
                    { "Mensaje", ex.Message }
                });

            // En caso de error, retornar null para todos
            return (null, null, null);
        }
        catch (Exception ex)
        {
            logger?.Error(
                "Error inesperado al parsear JSON de teléfonos",
                ex,
                new Dictionary<string, string>
                {
                    { "TelefonosJson", telefonosJson ?? "null" },
                    { "Mensaje", ex.Message }
                });

            return (null, null, null);
        }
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
