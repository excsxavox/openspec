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
    private const string ClaveAccion = "Accion";
    private const string ClaveController = "Controller";
    private const string ClaveExceptionType = "ExceptionType";
    private const string ClaveExceptionMessage = "ExceptionMessage";
    private const string ClaveIdCompania = "IdCompania";
    private const string ClaveTotalRaices = "TotalRaices";
    private const string ClaveEntidad = "Entidad";
    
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
            { ClaveAccion, accion },
            { ClaveController, typeof(TController).Name },
            { ClaveExceptionType, ex.GetType().Name },
            { ClaveExceptionMessage, ex.Message }
        });
    }

    /// <summary>
    /// Logs de advertencia para entidades no encontradas
    /// </summary>
    protected void LogWarningNoEncontrado(Exception ex, string entidad)
    {
        _loggerEventGrid.Warning("{Entidad} no encontrada", new Dictionary<string, string>
        {
            { ClaveEntidad, entidad },
            { ClaveController, typeof(TController).Name },
            { ClaveExceptionType, ex.GetType().Name },
            { ClaveExceptionMessage, ex.Message }
        });
    }

    /// <summary>
    /// Logs de error general
    /// </summary>
    protected void LogError(Exception ex, string accion)
    {
        _loggerEventGrid.Error("Error al {Accion}", ex, new Dictionary<string, string>
        {
            { ClaveAccion, accion },
            { ClaveController, typeof(TController).Name },
            { ClaveExceptionType, ex.GetType().Name },
            { ClaveExceptionMessage, ex.Message }
        });
    }

    /// <summary>
    /// Helper genérico para obtener jerarquía de entidades
    /// Elimina duplicación entre controladores similares
    /// </summary>
    /// <typeparam name="TRespuesta">Tipo de respuesta de la jerarquía</typeparam>
    /// <param name="idCompania">ID de la compañía (opcional)</param>
    /// <param name="accion">Nombre de la acción para logging</param>
    /// <param name="mensajeSolicitud">Mensaje de log para la solicitud</param>
    /// <param name="mensajeExito">Mensaje de éxito</param>
    /// <param name="obtenerTotalRaices">Función para obtener el total de raíces de la respuesta</param>
    /// <param name="ejecutarCasoDeUso">Función que ejecuta el caso de uso</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta HTTP con la jerarquía</returns>
    protected async Task<IActionResult> ObtenerJerarquiaAsync<TRespuesta>(
        Guid? idCompania,
        string accion,
        string mensajeSolicitud,
        string mensajeExito,
        Func<TRespuesta, int> obtenerTotalRaices,
        Func<Guid, CancellationToken, Task<TRespuesta>> ejecutarCasoDeUso,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idCompaniaFinal = ObtenerIdCompania(idCompania);

            _loggerEventGrid.Info(mensajeSolicitud, new Dictionary<string, string>
            {
                { ClaveAccion, accion },
                { ClaveIdCompania, idCompaniaFinal.ToString() }
            });

            var resultado = await ejecutarCasoDeUso(idCompaniaFinal, cancellationToken);

            _loggerEventGrid.Info($"{mensajeExito} exitosamente", new Dictionary<string, string>
            {
                { ClaveIdCompania, idCompaniaFinal.ToString() },
                { ClaveTotalRaices, obtenerTotalRaices(resultado).ToString() }
            });

            return this.Ok(resultado, $"{mensajeExito} exitosamente");
        }
        catch (ArgumentException ex)
        {
            LogWarningValidacion(ex, accion);
            return this.BadRequest("IdCompania requerido", ex.Message);
        }
        catch (Exception ex)
        {
            return ManejarExcepcion(ex, $"Error al {mensajeExito}");
        }
    }

    /// <summary>
    /// Helper genérico para obtener una entidad por su ID
    /// Elimina duplicación entre controladores similares
    /// </summary>
    /// <typeparam name="TRespuesta">Tipo de respuesta de la entidad</typeparam>
    /// <param name="idEntidad">ID de la entidad</param>
    /// <param name="accion">Nombre de la acción para logging</param>
    /// <param name="nombreEntidad">Nombre de la entidad para mensajes</param>
    /// <param name="obtenerNombreEntidad">Función para obtener el nombre de la entidad desde la respuesta</param>
    /// <param name="ejecutarCasoDeUso">Función que ejecuta el caso de uso</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta HTTP con la entidad</returns>
    protected async Task<IActionResult> ObtenerPorIdAsync<TRespuesta>(
        Guid idEntidad,
        string accion,
        string nombreEntidad,
        Func<TRespuesta, string> obtenerNombreEntidad,
        Func<Guid, CancellationToken, Task<TRespuesta>> ejecutarCasoDeUso,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info($"Solicitud de {nombreEntidad} por ID", new Dictionary<string, string>
            {
                { ClaveAccion, accion },
                { $"Id{nombreEntidad}", idEntidad.ToString() }
            });

            var resultado = await ejecutarCasoDeUso(idEntidad, cancellationToken);

            _loggerEventGrid.Info($"{nombreEntidad} obtenido exitosamente", new Dictionary<string, string>
            {
                { $"Id{nombreEntidad}", idEntidad.ToString() },
                { $"Nombre{nombreEntidad}", obtenerNombreEntidad(resultado) }
            });

            return this.Ok(resultado, $"{nombreEntidad} obtenido exitosamente");
        }
        catch (Exception ex)
        {
            return ManejarExcepcion(ex, $"Error al obtener el {nombreEntidad}");
        }
    }
}
