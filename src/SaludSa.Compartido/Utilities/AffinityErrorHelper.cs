using System.Text.Json;

namespace SaludSa.Compartido.Utilities;

/// <summary>
/// Helper para manejar y extraer errores de Affinity de manera unificada.
/// </summary>
public static class AffinityErrorHelper
{
    /// <summary>
    /// Obtiene el mensaje de error de Affinity desde una respuesta JSON.
    /// Unifica la lógica para extraer errores de Affinity y devolver el JSON completo del error.
    /// </summary>
    /// <param name="contenidoRespuesta">Contenido de la respuesta HTTP o JSON de Affinity</param>
    /// <param name="mensajeErrorPorDefecto">Mensaje de error por defecto si no se puede extraer uno válido</param>
    /// <param name="opcionesJson">Opciones de serialización JSON (opcional)</param>
    /// <returns>Mensaje de error extraído o el contenido completo si es un error de Affinity</returns>
    public static string ObtenerMensajeErrorAffinity(
        string? contenidoRespuesta,
        string? mensajeErrorPorDefecto = null,
        JsonSerializerOptions? opcionesJson = null)
    {
        if (string.IsNullOrWhiteSpace(contenidoRespuesta))
        {
            return mensajeErrorPorDefecto ?? "Error";
        }

        // Si es un JSON de error de Affinity (contiene "errors" o "error"), devolver el JSON completo
        if (EsJsonErrorAffinity(contenidoRespuesta))
        {
            return contenidoRespuesta;
        }

        // Intentar extraer el mensaje desde el JSON
        try
        {
            if (!contenidoRespuesta.TrimStart().StartsWith('{'))
            {
                // No es JSON, devolver el contenido original o el mensaje por defecto
                return !string.IsNullOrWhiteSpace(contenidoRespuesta) ? contenidoRespuesta : mensajeErrorPorDefecto ?? "Error";
            }

            var opciones = opcionesJson ?? new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var errorJson = JsonSerializer.Deserialize<JsonElement>(contenidoRespuesta, opciones);
            
            // Si tiene "errors" o "error", devolver el JSON completo
            if (errorJson.TryGetProperty("errors", out _) || errorJson.TryGetProperty("error", out _))
            {
                return contenidoRespuesta;
            }
            
            // Intentar extraer el mensaje de la propiedad "message"
            if (errorJson.TryGetProperty("message", out var messageElement))
            {
                var messageValue = messageElement.GetString();
                
                if (!string.IsNullOrWhiteSpace(messageValue))
                {
                    // Si el mensaje es un JSON de error de Affinity, usarlo directamente
                    if (EsJsonErrorAffinity(messageValue))
                    {
                        return messageValue;
                    }
                    
                    return messageValue;
                }
            }
            
            // Si no hay mensaje específico pero el contenido es JSON válido, verificar si es error de Affinity
            if (EsJsonErrorAffinity(contenidoRespuesta))
            {
                return contenidoRespuesta;
            }
            
            // Si el mensaje extraído está vacío o es genérico, y el contenido original es JSON de error, usar el contenido original
            return contenidoRespuesta;
        }
        catch
        {
            // Si no es JSON válido o hay error al parsear, verificar si es error de Affinity antes de devolver
            if (EsJsonErrorAffinity(contenidoRespuesta))
            {
                return contenidoRespuesta;
            }
            
            // Devolver el contenido original o el mensaje por defecto
            return !string.IsNullOrWhiteSpace(contenidoRespuesta) ? contenidoRespuesta : mensajeErrorPorDefecto ?? "Error";
        }
    }

    /// <summary>
    /// Verifica si el contenido es un JSON de error de Affinity (contiene "errors" o "error").
    /// </summary>
    /// <param name="contenido">Contenido a verificar</param>
    /// <returns>True si es un JSON de error de Affinity</returns>
    public static bool EsJsonErrorAffinity(string? contenido)
    {
        if (string.IsNullOrWhiteSpace(contenido))
        {
            return false;
        }

        var contenidoTrimmed = contenido.TrimStart();
        return contenidoTrimmed.StartsWith('{') &&
               (contenido.Contains("\"errors\"") || contenido.Contains("\"error\""));
    }
}
