using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Api.PuntosFinales;

/// <summary>
/// Clase base para controladores de entidades jerárquicas (Zonas, Lugares, etc.)
/// Elimina la duplicación de código entre controladores similares
/// </summary>
/// <typeparam name="TController">Tipo del controlador derivado</typeparam>
public abstract class JerarquiaControladorBase<TController> : ControllerBase
    where TController : ControllerBase
{
    protected readonly ILoggerPort _loggerEventGrid;

    protected JerarquiaControladorBase(
        ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene el idCompania desde la ruta o del token JWT
    /// </summary>
    protected Guid ObtenerIdCompania(Guid? idCompaniaRuta)
    {
        if (idCompaniaRuta.HasValue && idCompaniaRuta.Value != Guid.Empty)
        {
            return idCompaniaRuta.Value;
        }

        var idCompaniaDelToken = User.ObtenerIdCompania();
        
        if (!idCompaniaDelToken.HasValue)
        {
            throw new ArgumentException("No se encontró información de compañía en el token y no se proporcionó en la ruta");
        }
        
        return idCompaniaDelToken.Value;
    }

    /// <summary>
    /// Maneja las excepciones comunes y retorna la respuesta HTTP apropiada
    /// </summary>
    protected IActionResult ManejarExcepcion(Exception ex, string mensajeError)
    {
        return ex switch
        {
            ArgumentException => this.BadRequest("Error de validación", new List<string> { ex.Message }),
            EntidadNoEncontradaExcepcion => this.NotFound(mensajeError, new List<string> { ex.Message }),
            _ => this.ErrorDesdeExcepcion(ex, mensajeError)
        };
    }

    /// <summary>
    /// Logs de advertencia para errores de validación
    /// </summary>
    protected void LogWarningValidacion(Exception ex, string accion)
    {
        _loggerEventGrid.Warning("Error de validación al {Accion}", new Dictionary<string, string>
        {
            { "Accion", accion },
            { "Controller", typeof(TController).Name },
            { "ExceptionType", ex.GetType().Name },
            { "ExceptionMessage", ex.Message }
        });
    }

    /// <summary>
    /// Logs de advertencia para entidades no encontradas
    /// </summary>
    protected void LogWarningNoEncontrado(Exception ex, string entidad)
    {
        _loggerEventGrid.Warning("{Entidad} no encontrada", new Dictionary<string, string>
        {
            { "Entidad", entidad },
            { "Controller", typeof(TController).Name },
            { "ExceptionType", ex.GetType().Name },
            { "ExceptionMessage", ex.Message }
        });
    }

    /// <summary>
    /// Logs de error general
    /// </summary>
    protected void LogError(Exception ex, string accion)
    {
        _loggerEventGrid.Error("Error al {Accion}", ex, new Dictionary<string, string>
        {
            { "Accion", accion },
            { "Controller", typeof(TController).Name },
            { "ExceptionType", ex.GetType().Name },
            { "ExceptionMessage", ex.Message }
        });
    }
}
