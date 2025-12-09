namespace SaludSa.Compartido.Logging.Abstractions;

/// <summary>
/// Puerto para logging independiente. Permite diferentes implementaciones
/// sin acoplar el código de aplicación a una tecnología específica.
/// </summary>
public interface ILoggerPort
{
    /// <summary>
    /// Registra un mensaje de información
    /// </summary>
    void Info(string message);
    
    /// <summary>
    /// Registra un mensaje de información con propiedades adicionales
    /// </summary>
    void Info(string message, Dictionary<string, string>? propiedades = null);
    
    /// <summary>
    /// Registra un mensaje de error
    /// </summary>
    void Error(string message, Exception? ex = null);
    
    /// <summary>
    /// Registra un mensaje de error con propiedades adicionales
    /// </summary>
    void Error(string message, Exception? ex = null, Dictionary<string, string>? propiedades = null);
    
    /// <summary>
    /// Registra un mensaje de advertencia
    /// </summary>
    void Warning(string message, Dictionary<string, string>? propiedades = null);
    
    /// <summary>
    /// Registra un mensaje de depuración
    /// </summary>
    void Debug(string message, Dictionary<string, string>? propiedades = null);
}

