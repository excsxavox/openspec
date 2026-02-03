using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Reportes.Infraestructura.Helpers;

/// <summary>
/// Helper para procesar filtros dinámicos de zonificación basados en el campo ID_JSON de Fabric.
/// El campo ID_JSON puede tener diferentes estructuras:
/// - {"zona": "630", "sucursal": "631", "agencia": "632"}
/// - {"provincia": "680", "ciudad": "681", "agencia": "682"}
/// - {"region": "144", "zona": "193", "agencia": "657"}
/// </summary>
public static class FiltrosDinamicosHelper
{
    /// <summary>
    /// Mapea los nombres de filtros del frontend a los nombres en el JSON de Fabric.
    /// Retorna null si el filtro no debe aplicarse (no existe en el JSON)
    /// </summary>
    public static string? MapearNombreFiltro(string nombreFiltro)
    {
        return nombreFiltro.ToLowerInvariant() switch
        {
            "region" => "region",     // Existe en algunos JSON de Fabric
            "zona" => "zona",         // Coincide
            "sucursal" => "sucursal", // Coincide
            "agencia" => "agencia",   // Coincide
            "provincia" => "provincia", // Existe en algunos JSON de Fabric
            "ciudad" => "ciudad",     // Existe en algunos JSON de Fabric
            _ => null                 // Si no hay mapeo específico, retornar null para ignorar el filtro
        };
    }

    /// <summary>
    /// Escapa caracteres especiales para el patrón LIKE de SQL Server.
    /// Escapa: %, _, [, ], \
    /// </summary>
    public static string EscaparParaLike(string valor)
    {
        return valor
            .Replace("[", "[[]")
            .Replace("%", "[%]")
            .Replace("_", "[_]")
            .Replace("\\", "[\\]");
    }

    /// <summary>
    /// Procesa un filtro dinámico y retorna el patrón LIKE para aplicar en la consulta.
    /// Retorna null si el filtro no debe aplicarse.
    /// </summary>
    public static string? ProcesarFiltro(
        KeyValuePair<string, JsonElement> filtro,
        ILogger? logger = null)
    {
        if (!ValidarFiltroBasico(filtro))
            return null;

        var key = filtro.Key.Trim();
        var value = ExtraerValorFiltro(filtro.Value, key, logger);
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var keyMapeado = MapearNombreFiltro(key);
        if (string.IsNullOrWhiteSpace(keyMapeado))
        {
            LogWarningFiltroNoAplica(logger, key);
            return null;
        }

        return ConstruirPatronLike(keyMapeado, value, logger, key);
    }

    private static bool ValidarFiltroBasico(KeyValuePair<string, JsonElement> filtro)
    {
        return !string.IsNullOrWhiteSpace(filtro.Key) && filtro.Value.ValueKind != JsonValueKind.Null;
    }

    private static string? ExtraerValorFiltro(JsonElement jsonElement, string key, ILogger? logger)
    {
        try
        {
            return jsonElement.ValueKind switch
            {
                JsonValueKind.String => jsonElement.GetString(),
                JsonValueKind.Number => jsonElement.GetInt32().ToString(),
                JsonValueKind.Array => ExtraerValorDeArray(jsonElement, key, logger),
                _ => null
            };
        }
        catch (Exception ex)
        {
            if (logger != null && logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(ex, "Error al procesar filtro dinámico {Key}: {Error}", key, ex.Message);
            }
            return null;
        }
    }

    /// <summary>
    /// Extrae el primer valor válido de un array JSON.
    /// Si el array tiene múltiples valores, toma el primero.
    /// </summary>
    private static string? ExtraerValorDeArray(JsonElement arrayElement, string key, ILogger? logger)
    {
        if (arrayElement.GetArrayLength() == 0)
            return null;

        // Tomar el primer elemento del array
        var firstElement = arrayElement[0];
        
        return firstElement.ValueKind switch
        {
            JsonValueKind.String => firstElement.GetString(),
            JsonValueKind.Number => firstElement.GetInt32().ToString(),
            _ => null
        };
    }

    private static void LogWarningFiltroNoAplica(ILogger? logger, string key)
    {
        if (logger != null && logger.IsEnabled(LogLevel.Warning))
        {
            logger.LogWarning("Filtro '{Key}' no se aplicará porque no existe en el JSON de Fabric", key);
        }
    }

    private static string? ConstruirPatronLike(string keyMapeado, string value, ILogger? logger, string originalKey)
    {
        var valorLimpio = value.Trim().Trim('"').Trim();
        var valorEscapado = EscaparParaLike(valorLimpio);
        // Usar % entre los dos puntos y el valor para manejar espacios: "agencia": "204" o "agencia":"204"
        var pattern = $"%\"{keyMapeado}\":%\"{valorEscapado}\"%";

        if (logger != null && logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Aplicando filtro dinámico: Key='{OriginalKey}' (Mapeado='{MapeadoKey}'), Value='{Value}', Pattern='{Pattern}'",
                originalKey, keyMapeado, valorLimpio, pattern);
        }

        return pattern;
    }
}

