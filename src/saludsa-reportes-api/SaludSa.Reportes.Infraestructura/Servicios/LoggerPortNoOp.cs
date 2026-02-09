using System.Collections.Generic;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación de ILoggerPort que no hace nada. Se usa cuando EventGrid no está configurado para que la API pueda arrancar.
/// </summary>
public class LoggerPortNoOp : ILoggerPort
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
