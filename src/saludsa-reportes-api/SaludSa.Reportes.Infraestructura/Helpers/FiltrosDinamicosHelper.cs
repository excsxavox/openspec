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
        var key = filtro.Key;
        var jsonElement = filtro.Value;

        if (string.IsNullOrWhiteSpace(key)) return null;

        if (jsonElement.ValueKind == JsonValueKind.Null) return null;

        string? value = null;
        try
        {
            if (jsonElement.ValueKind == JsonValueKind.String)
            {
                value = jsonElement.GetString();
            }
            else if (jsonElement.ValueKind == JsonValueKind.Number)
            {
                value = jsonElement.GetInt32().ToString();
            }
            else
            {
                if (logger != null && logger.IsEnabled(LogLevel.Warning))
                {
                    logger.LogWarning("Tipo de valor no soportado para filtro dinámico '{Key}': {ValueKind}", key, jsonElement.ValueKind);
                }
                return null;
            }
        }
        catch (Exception ex)
        {
            if (logger != null && logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(ex, "Error al procesar filtro dinámico {Key}: {Error}", key, ex.Message);
            }
            return null;
        }

        if (string.IsNullOrWhiteSpace(value)) return null;

        // Mapear nombres del frontend a nombres del JSON de Fabric
        var keyMapeado = MapearNombreFiltro(key.Trim());

        // Si el mapeo retorna null o vacío, significa que este filtro no aplica para el JSON de Fabric
        if (string.IsNullOrWhiteSpace(keyMapeado))
        {
            if (logger != null && logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning("Filtro '{Key}' no se aplicará porque no existe en el JSON de Fabric", key);
            }
            return null;
        }

        // Limpiar el valor: remover comillas si las tiene y espacios
        var valorLimpio = value.Trim().Trim('"').Trim();

        // Escapar caracteres especiales para el patrón LIKE de SQL Server
        var valorEscapado = EscaparParaLike(valorLimpio);

        // Construir patrón para LIKE: busca "key":"value" en el JSON
        // El patrón correcto es: %"key":"value"%
        var pattern = $"%\"{keyMapeado}\":\"{valorEscapado}\"%";

        if (logger != null && logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Aplicando filtro dinámico: Key='{OriginalKey}' (Mapeado='{MapeadoKey}'), Value='{Value}', Pattern='{Pattern}'",
                key, keyMapeado, valorLimpio, pattern);
        }

        return pattern;
    }
}

