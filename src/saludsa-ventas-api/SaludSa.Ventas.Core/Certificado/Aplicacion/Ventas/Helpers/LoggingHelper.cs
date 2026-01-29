using System.Collections.Generic;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

/// <summary>
/// Helper para simplificar el logging en casos de uso de ventas
/// </summary>
public static class LoggingHelper
{
    /// <summary>
    /// Crea un diccionario de logging con valores comunes
    /// </summary>
    public static Dictionary<string, string> CrearLogData(params (string Key, string Value)[] datos)
    {
        var dict = new Dictionary<string, string>();
        foreach (var (key, value) in datos)
        {
            dict[key] = value;
        }
        return dict;
    }

    /// <summary>
    /// Crea un diccionario de logging con un valor nullable
    /// </summary>
    public static Dictionary<string, string> CrearLogDataConNullable(string key, object? valor)
    {
        return new Dictionary<string, string>
        {
            { key, valor?.ToString() ?? "null" }
        };
    }

    /// <summary>
    /// Crea un diccionario de logging con múltiples valores nullable
    /// </summary>
    public static Dictionary<string, string> CrearLogDataConNullables(params (string Key, object? Value)[] datos)
    {
        var dict = new Dictionary<string, string>();
        foreach (var (key, value) in datos)
        {
            dict[key] = value?.ToString() ?? "null";
        }
        return dict;
    }

    /// <summary>
    /// Log de información con datos simplificados
    /// </summary>
    public static void LogInfo(ILoggerPort logger, string mensaje, params (string Key, string Value)[] datos)
    {
        logger.Info(mensaje, CrearLogData(datos));
    }

    /// <summary>
    /// Log de advertencia con datos simplificados
    /// </summary>
    public static void LogWarning(ILoggerPort logger, string mensaje, params (string Key, string Value)[] datos)
    {
        logger.Warning(mensaje, CrearLogData(datos));
    }

    /// <summary>
    /// Log de error con datos simplificados
    /// </summary>
    public static void LogError(ILoggerPort logger, string mensaje, Exception ex, params (string Key, string Value)[] datos)
    {
        logger.Error(mensaje, ex, CrearLogData(datos));
    }
}
