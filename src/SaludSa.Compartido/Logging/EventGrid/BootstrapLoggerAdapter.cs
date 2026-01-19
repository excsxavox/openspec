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
    private const string MessageTemplate = "{Message}";
    
    private readonly ILogger<BootstrapLoggerAdapter>? _logger;

    public BootstrapLoggerAdapter(ILogger<BootstrapLoggerAdapter>? logger)
    {
        _logger = logger;
    }

    public void Info(string message)
    {
        if (_logger != null && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(MessageTemplate, message);
        }
    }

    public void Info(string message, Dictionary<string, string>? propiedades)
    {
        if (_logger != null && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(MessageTemplate, message);
        }
    }

    public void Error(string message, Exception? ex)
    {
        if (_logger != null && _logger.IsEnabled(LogLevel.Error))
        {
            if (ex != null)
            {
                _logger.LogError(ex, MessageTemplate, message);
            }
            else
            {
                _logger.LogError(MessageTemplate, message);
            }
        }
    }

    public void Error(string message, Exception? ex, Dictionary<string, string>? propiedades)
    {
        if (_logger != null && _logger.IsEnabled(LogLevel.Error))
        {
            if (ex != null)
            {
                _logger.LogError(ex, MessageTemplate, message);
            }
            else
            {
                _logger.LogError(MessageTemplate, message);
            }
        }
    }

    public void Warning(string message)
    {
        if (_logger != null && _logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning(MessageTemplate, message);
        }
    }
    
    public void Warning(string message, Dictionary<string, string> propiedades)
    {
        if (_logger != null && _logger.IsEnabled(LogLevel.Warning))
        {
            _logger.LogWarning(MessageTemplate, message);
        }
    }

    public void Debug(string message)
    {
        if (_logger != null && _logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(MessageTemplate, message);
        }
    }
    
    public void Debug(string message, Dictionary<string, string> propiedades)
    {
        if (_logger != null && _logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(MessageTemplate, message);
        }
    }
}
