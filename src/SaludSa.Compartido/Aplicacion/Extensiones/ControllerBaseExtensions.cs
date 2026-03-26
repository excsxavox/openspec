using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Aplicacion.Extensiones;

/// <summary>
/// Extensiones para ControllerBase para facilitar el uso de RespuestaApi
/// </summary>
public static class ControllerBaseExtensions
{
    /// <summary>
    /// Retorna una respuesta exitosa con datos
    /// </summary>
    public static IActionResult Ok<T>(this ControllerBase controller, T data, string mensaje = "Operación exitosa")
    {
        var respuesta = RespuestaApi<T>.Exito(data, mensaje);
        return new OkObjectResult(respuesta);
    }

    /// <summary>
    /// Retorna una respuesta exitosa sin datos
    /// </summary>
    public static IActionResult Ok(this ControllerBase controller, string mensaje = "Operación exitosa")
    {
        var respuesta = RespuestaApi.Exito(mensaje);
        return new OkObjectResult(respuesta);
    }

    /// <summary>
    /// Retorna una respuesta de error 400 (Bad Request) con solo el mensaje indicado (sin detalle).
    /// Útil para respuestas estandarizadas donde se expone únicamente el error concreto.
    /// </summary>
    public static IActionResult BadRequest(this ControllerBase controller, string mensaje)
    {
        var respuesta = RespuestaApi.Error(400, mensaje, (List<string>?)null);
        return new BadRequestObjectResult(respuesta);
    }

    /// <summary>
    /// Retorna una respuesta de error 400 (Bad Request) con mensaje y lista de detalles
    /// </summary>
    public static IActionResult BadRequest(this ControllerBase controller, string mensaje, List<string>? detalle)
    {
        var respuesta = RespuestaApi.Error(400, mensaje, detalle);
        return new BadRequestObjectResult(respuesta);
    }

    /// <summary>
    /// Retorna una respuesta de error 400 (Bad Request) con un solo detalle
    /// </summary>
    public static IActionResult BadRequest(this ControllerBase controller, string mensaje, string detalle)
    {
        var respuesta = RespuestaApi.Error(400, mensaje, detalle);
        return new BadRequestObjectResult(respuesta);
    }

    /// <summary>
    /// Retorna una respuesta de error 404 (Not Found)
    /// </summary>
    public static IActionResult NotFound(this ControllerBase controller, string mensaje = "Recurso no encontrado", List<string>? detalle = null)
    {
        var respuesta = RespuestaApi.Error(404, mensaje, detalle);
        return new NotFoundObjectResult(respuesta);
    }

    /// <summary>
    /// Retorna una respuesta de error 403 (Forbidden) - sin permiso para acceder al recurso
    /// </summary>
    public static IActionResult Forbid(this ControllerBase controller, string mensaje = "No tiene acceso a este recurso", List<string>? detalle = null)
    {
        var respuesta = RespuestaApi.Error(403, mensaje, detalle);
        return new ObjectResult(respuesta)
        {
            StatusCode = 403
        };
    }

    /// <summary>
    /// Retorna una respuesta de error 500 (Internal Server Error)
    /// </summary>
    public static IActionResult InternalServerError(this ControllerBase controller, string mensaje = "Error interno del servidor", List<string>? detalle = null)
    {
        var respuesta = RespuestaApi.Error(500, mensaje, detalle);
        return new ObjectResult(respuesta)
        {
            StatusCode = 500
        };
    }

    /// <summary>
    /// Retorna una respuesta de error 500 (Internal Server Error) con un solo detalle
    /// </summary>
    public static IActionResult InternalServerError(this ControllerBase controller, string mensaje, string detalle)
    {
        var respuesta = RespuestaApi.Error(500, mensaje, detalle);
        return new ObjectResult(respuesta)
        {
            StatusCode = 500
        };
    }

    /// <summary>
    /// Retorna una respuesta con código de estado personalizado
    /// </summary>
    public static IActionResult Respuesta<T>(this ControllerBase controller, RespuestaApi<T> respuesta)
    {
        return respuesta.Resultado.Codigo switch
        {
            200 => new OkObjectResult(respuesta),
            201 => new ObjectResult(respuesta) { StatusCode = 201 },
            400 => new BadRequestObjectResult(respuesta),
            404 => new NotFoundObjectResult(respuesta),
            500 => new ObjectResult(respuesta) { StatusCode = 500 },
            _ => new ObjectResult(respuesta) { StatusCode = respuesta.Resultado.Codigo }
        };
    }

    /// <summary>
    /// Retorna una respuesta con código de estado personalizado (sin datos)
    /// </summary>
    public static IActionResult Respuesta(this ControllerBase controller, RespuestaApi respuesta)
    {
        return respuesta.Resultado.Codigo switch
        {
            200 => new OkObjectResult(respuesta),
            201 => new ObjectResult(respuesta) { StatusCode = 201 },
            400 => new BadRequestObjectResult(respuesta),
            404 => new NotFoundObjectResult(respuesta),
            500 => new ObjectResult(respuesta) { StatusCode = 500 },
            _ => new ObjectResult(respuesta) { StatusCode = respuesta.Resultado.Codigo }
        };
    }

    /// <summary>
    /// Retorna una respuesta de error desde una excepción
    /// </summary>
    public static IActionResult ErrorDesdeExcepcion(this ControllerBase controller, Exception ex, string mensaje = "Error al procesar la solicitud")
    {
        var detalles = new List<string> { ex.Message };
        
        if (ex.InnerException != null)
        {
            detalles.Add($"Error interno: {ex.InnerException.Message}");
        }

        // En desarrollo, incluir stack trace
        #if DEBUG
        detalles.Add($"Stack Trace: {ex.StackTrace}");
        #endif

        return controller.InternalServerError(mensaje, detalles);
    }

    /// <summary>
    /// Retorna una respuesta exitosa con datos paginados usando el helper centralizado
    /// </summary>
    /// <typeparam name="T">Tipo de elementos en la lista de datos</typeparam>
    /// <param name="controller">Instancia del controlador</param>
    /// <param name="datos">Lista de datos de la página actual</param>
    /// <param name="totalRegistros">Total de registros encontrados</param>
    /// <param name="paginaActual">Página actual (inicia en 1)</param>
    /// <param name="tamanoPagina">Tamaño de página (cantidad de registros por página)</param>
    /// <param name="mensaje">Mensaje opcional de la respuesta</param>
    /// <returns>Respuesta API con estructura estándar de datos paginados</returns>
    public static IActionResult OkPaginado<T>(
        this ControllerBase controller,
        List<T> datos,
        int totalRegistros,
        int paginaActual,
        int tamanoPagina,
        string? mensaje = null)
    {
        var respuesta = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos,
            totalRegistros,
            paginaActual,
            tamanoPagina,
            mensaje);

        return new OkObjectResult(respuesta);
    }

    /// <summary>
    /// Retorna una respuesta exitosa con datos paginados usando información de paginación precalculada
    /// </summary>
    /// <typeparam name="T">Tipo de elementos en la lista de datos</typeparam>
    /// <param name="controller">Instancia del controlador</param>
    /// <param name="datos">Lista de datos de la página actual</param>
    /// <param name="informacionPaginacion">Información de paginación precalculada</param>
    /// <param name="mensaje">Mensaje opcional de la respuesta</param>
    /// <returns>Respuesta API con estructura estándar de datos paginados</returns>
    public static IActionResult OkPaginado<T>(
        this ControllerBase controller,
        List<T> datos,
        InformacionPaginacion informacionPaginacion,
        string? mensaje = null)
    {
        var respuesta = RespuestaPaginadaHelper.CrearRespuestaExito(
            datos,
            informacionPaginacion,
            mensaje);

        return new OkObjectResult(respuesta);
    }

    /// <summary>
    /// Retorna una respuesta 201 (Created) con datos en formato estándar
    /// </summary>
    /// <typeparam name="T">Tipo de datos a retornar</typeparam>
    /// <param name="controller">Instancia del controlador</param>
    /// <param name="data">Datos a retornar</param>
    /// <param name="mensaje">Mensaje de la respuesta</param>
    /// <returns>Respuesta 201 con formato estándar</returns>
    public static IActionResult Created<T>(
        this ControllerBase controller,
        T data,
        string mensaje = "Recurso creado exitosamente")
    {
        var respuesta = new RespuestaApi<T>(data, 201, mensaje);
        return new ObjectResult(respuesta)
        {
            StatusCode = 201
        };
    }

    /// <summary>
    /// Retorna una respuesta API basada en la respuesta del repositorio.
    /// Determina automáticamente si debe ser paginada o no y construye la respuesta apropiada.
    /// </summary>
    /// <typeparam name="T">Tipo de elementos en la lista de datos</typeparam>
    /// <param name="controller">Instancia del controlador</param>
    /// <param name="respuestaRepositorio">Respuesta del repositorio que encapsula todos los datos necesarios</param>
    /// <param name="mensaje">Mensaje opcional de la respuesta</param>
    /// <returns>Respuesta API paginada o sin paginación según corresponda</returns>
    public static IActionResult RespuestaDesdeRepositorio<T>(
        this ControllerBase controller,
        RespuestaConsultaRepositorio<T> respuestaRepositorio,
        string? mensaje = null)
    {
        var respuesta = RespuestaPaginadaHelper.CrearRespuestaDesdeRepositorio(
            respuestaRepositorio,
            mensaje);

        // Retornar según el tipo de respuesta
        if (respuesta is RespuestaApi<DatosPaginados<T>> respuestaPaginada)
        {
            return controller.Respuesta(respuestaPaginada);
        }
        else if (respuesta is RespuestaApi<List<T>> respuestaSinPaginacion)
        {
            return controller.Respuesta(respuestaSinPaginacion);
        }

        // Fallback (no debería llegar aquí)
        return controller.InternalServerError("Error inesperado al construir la respuesta");
    }

    /// <summary>
    /// Retorna una respuesta de health check estándar para el servicio
    /// Encapsula la lógica común de logging y construcción de respuesta
    /// </summary>
    /// <param name="controller">Instancia del controlador</param>
    /// <param name="loggerEventGrid">Logger de Event Grid para registrar el health check</param>
    /// <param name="mensajeServicio">Mensaje personalizado del servicio (ej: "API Requerimientos SaludSa funcionando correctamente")</param>
    /// <param name="version">Versión del servicio (opcional, por defecto "1.0.0")</param>
    /// <returns>Respuesta OK con información del health check</returns>
    public static IActionResult HealthCheck(
        this ControllerBase controller,
        ILoggerPort loggerEventGrid,
        string mensajeServicio,
        string version = "1.0.0")
    {
        var servicioNombre = Assembly.GetEntryAssembly()?.GetName().Name ?? "Desconocido";
        var endpoint = controller.HttpContext.Request.Path.Value ?? "/";

        loggerEventGrid.Info("Health check ejecutado", new Dictionary<string, string>
        {
            { "Servicio", servicioNombre },
            { "Endpoint", endpoint }
        });

        return new OkObjectResult(new
        {
            mensaje = mensajeServicio,
            timestamp = DateTime.UtcNow,
            version = version,
            servicio = servicioNombre
        });
    }
}

