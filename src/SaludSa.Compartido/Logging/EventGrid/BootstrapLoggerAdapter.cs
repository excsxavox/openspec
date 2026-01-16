using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Logger temporal para el bootstrap que usa ILogger de Microsoft.
/// Se usa durante la configuración inicial antes de que EventGrid esté disponible.
/// </summary>
internal class BootstrapLoggerAdapter : ILoggerPort
{
    private readonly ILogger<BootstrapLoggerAdapter>? _logger;

    public BootstrapLoggerAdapter(ILogger<BootstrapLoggerAdapter>? logger)
    {
        _logger = logger;
    }

    public void Info(string message)
    {
        _logger?.LogInformation(message);
    }

    public void Info(string message, Dictionary<string, string>? propiedades = null)
    {
        _logger?.LogInformation(message);
    }

    public void Error(string message, Exception? ex = null)
    {
        if (ex != null)
        {
            _logger?.LogError(ex, message);
        }
        else
        {
            _logger?.LogError(message);
        }
    }

    public void Error(string message, Exception? ex = null, Dictionary<string, string>? propiedades = null)
    {
        if (ex != null)
        {
            _logger?.LogError(ex, message);
        }
        else
        {
            _logger?.LogError(message);
        }
    }

    public void Warning(string message)
    {
        _logger?.LogWarning(message);
    }
    
    public void Warning(string message, Dictionary<string, string> propiedades)
    {
        _logger?.LogWarning(message);
    }

    public void Debug(string message)
    {
        _logger?.LogDebug(message);
    }
    
    public void Debug(string message, Dictionary<string, string> propiedades)
    {
        _logger?.LogDebug(message);
    }
}
