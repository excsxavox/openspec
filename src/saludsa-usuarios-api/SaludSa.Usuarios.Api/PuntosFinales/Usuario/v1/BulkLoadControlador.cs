using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Compartido.Aplicacion.Extensiones;
using System.Security.Claims;

namespace SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

[ApiController]
[Route("api/usuarios/v1/bulk-load")]
[Produces("application/json")]
public class BulkLoadControlador : ControllerBase
{
    private readonly IBulkLoadJobService _bulkLoadJobService;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del controlador de carga masiva
    /// </summary>
    /// <param name="bulkLoadJobService">Servicio para gestión de jobs de carga masiva</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones</param>
    public BulkLoadControlador(
        IBulkLoadJobService bulkLoadJobService,
        ILoggerPort loggerEventGrid)
    {
        _bulkLoadJobService = bulkLoadJobService ?? throw new ArgumentNullException(nameof(bulkLoadJobService));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Crea un nuevo job de carga masiva de usuarios desde un archivo Excel
    /// El job se encola automáticamente y las validaciones se realizan en el worker
    /// Siempre devuelve el JobId, incluso si hay errores de validación
    /// </summary>
    /// <param name="request">Request con el archivo Excel a cargar</param>
    /// <returns>Información del job creado (siempre devuelve el JobId, incluso si hay errores)</returns>
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<CrearBulkLoadJobResponse>> CrearJob(
        [FromForm] CrearBulkLoadJobRequest request,
        CancellationToken cancellationToken)
    {
        var archivo = request.Archivo;
        var idCompania = request.IdCompania;
        var usuarioCreacion = "sistema";

        // Validación mínima: que haya archivo
        if (archivo == null || archivo.Length == 0)
        {
            return BadRequest(new { error = "Debe enviar un archivo Excel" });
        }

        try
        {
            // Leer archivo en memoria
            byte[] archivoBytes;
            using (var memoryStream = new MemoryStream())
            {
                await archivo.CopyToAsync(memoryStream, cancellationToken);
                archivoBytes = memoryStream.ToArray();
            }

            // Crear job y subir archivo (esto lo encola automáticamente)
            // Las validaciones de IdCompania, extensión, tamaño, formato Excel se harán en el worker
            var response = await _bulkLoadJobService.CrearJobConArchivoAsync(
                archivo.FileName,
                archivoBytes,
                idCompania ?? Guid.Empty, // Puede ser null o Guid.Empty, el worker lo validará
                usuarioCreacion,
                cancellationToken);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear job de carga masiva", ex);
            
            // Crear job con error pero devolver el ID
            var responseError = await _bulkLoadJobService.CrearJobConErrorAsync(
                mensajeError: $"Error al crear job: {ex.Message}",
                nombreArchivo: archivo?.FileName,
                idCompania: idCompania,
                usuarioCreacion: usuarioCreacion,
                cancellationToken);
            
            return Ok(responseError);
        }
    }

    /// <summary>
    /// Reintenta automáticamente jobs que están atascados en "EnCola" por más de X minutos
    /// </summary>
    /// <param name="minutosTimeout">Minutos de espera antes de considerar un job como atascado (default: 5)</param>
    /// <returns>Cantidad de jobs reintentados</returns>
    /// <response code="200">Jobs reintentados exitosamente</response>
    /// <response code="500">Error al reintentar jobs</response>
    [HttpPost("reintentar-atascados")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> ReintentarJobsAtascados(
        [FromQuery] int minutosTimeout = 5,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cantidad = await _bulkLoadJobService.ReintentarJobsAtascadosAsync(minutosTimeout, cancellationToken);
            return Ok(new { mensaje = "Se reintentaron job(s) atascados", cantidadReintentados = cantidad });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al reintentar jobs atascados", ex);
            return StatusCode(500, new { error = "Error al reintentar jobs atascados" });
        }
    }

    /// <summary>
    /// Obtiene el estado de un job de carga masiva
    /// </summary>
    /// <param name="jobId">ID del job</param>
    /// <returns>Estado actual del job</returns>
    [HttpGet("{jobId}")]
    public async Task<ActionResult<EstadoBulkLoadJobResponse>> ObtenerEstado(
        string jobId,
        CancellationToken cancellationToken)
    {
        try
        {
            var estado = await _bulkLoadJobService.ObtenerEstadoAsync(jobId, cancellationToken);
            if (estado == null)
            {
                return NotFound(new { error = $"Job no encontrado: {jobId}" });
            }

            return Ok(estado);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener estado del job", ex);
            return StatusCode(500, new { error = "Error al obtener estado del job" });
        }
    }

    /// <summary>
    /// Ejecuta o reenvía un job específico por su ID a la cola de procesamiento
    /// Útil para jobs que se quedaron atascados en "EnCola", "Fallido" o "Procesando" (si está atascado más de 10 minutos)
    /// </summary>
    /// <param name="jobId">ID del job a ejecutar/reenviar</param>
    /// <returns>Resultado de la operación</returns>
    /// <response code="200">Job reenviado exitosamente a la cola</response>
    /// <response code="400">No se pudo reenviar el job (verifica que existe y está en un estado válido)</response>
    /// <response code="500">Error al reenviar el job</response>
    /// <remarks>
    /// Este endpoint permite ejecutar manualmente un job específico por su ID.
    /// Funciona con jobs en estado:
    /// - EnCola: Siempre se puede reenviar
    /// - Fallido: Se resetea y se reenvía
    /// - Procesando: Solo si lleva más de 10 minutos procesando (considerado atascado)
    /// </remarks>
    [HttpPost("{jobId}/ejecutar")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> EjecutarJob(
        string jobId,
        CancellationToken cancellationToken)
    {
        try
        {
            var resultado = await _bulkLoadJobService.ReenviarJobAsync(jobId, cancellationToken);
            if (!resultado)
            {
                // Obtener el estado actual del job para dar un mensaje más informativo
                var estado = await _bulkLoadJobService.ObtenerEstadoAsync(jobId, cancellationToken);
                if (estado == null)
                {
                    return BadRequest(new { error = $"Job no encontrado: {jobId}" });
                }
                
                var mensajeError = estado.Estado switch
                {
                    EstadoBulkLoadJob.Completado => "El job ya está completado y no puede reenviarse",
                    EstadoBulkLoadJob.Cancelado => "El job está cancelado y no puede reenviarse",
                    EstadoBulkLoadJob.Procesando => "El job está procesando actualmente. Si lleva más de 10 minutos, intenta nuevamente",
                    _ => $"El job está en estado '{estado.Estado}' y no puede reenviarse. Solo se pueden reenviar jobs en estado 'EnCola', 'Fallido' o 'Procesando' (atascado más de 10 minutos)"
                };
                
                return BadRequest(new { error = mensajeError, estadoActual = estado.Estado.ToString() });
            }

            return Ok(new { 
                mensaje = "Job reenviado exitosamente a la cola de procesamiento", 
                jobId,
                accion = "El job ha sido encolado y será procesado por el worker"
            });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al ejecutar job", ex);
            return StatusCode(500, new { error = "Error al ejecutar el job", detalle = ex.Message });
        }
    }

    /// <summary>
    /// Reenvía un job a la cola de procesamiento (alias de ejecutar, mantiene compatibilidad)
    /// </summary>
    /// <param name="jobId">ID del job a reenviar</param>
    /// <returns>Resultado de la operación</returns>
    [HttpPost("{jobId}/reenviar")]
    [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult> ReenviarJob(
        string jobId,
        CancellationToken cancellationToken)
    {
        // Redirigir a EjecutarJob para mantener compatibilidad
        return await EjecutarJob(jobId, cancellationToken);
    }
}