using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Implementación de ILoggerPort que no hace nada. Se usa cuando Event Grid no está configurado
/// para que la aplicación arranque y los servicios que requieren ILoggerPort se resuelvan.
/// </summary>
public sealed class NoOpLoggerPort : ILoggerPort
{
    /// <inheritdoc />
    public void Info(string message) { }

    /// <inheritdoc />
    public void Info(string message, Dictionary<string, string>? propiedades) { }

    /// <inheritdoc />
    public void Error(string message, Exception? ex) { }

    /// <inheritdoc />
    public void Error(string message, Exception? ex, Dictionary<string, string>? propiedades) { }

    /// <inheritdoc />
    public void Warning(string message) { }

    /// <inheritdoc />
    public void Warning(string message, Dictionary<string, string> propiedades) { }

    /// <inheritdoc />
    public void Debug(string message) { }

    /// <inheritdoc />
    public void Debug(string message, Dictionary<string, string> propiedades) { }
}
