using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using Reportes.Infraestructura.Servicios;

namespace Reportes.Api.PuntosFinales.Reporte.v1;

/// <summary>
/// Controlador para gestión de jobs de exportación asíncrona
/// </summary>
[ApiController]
[Route("api/reportes/v1/export-jobs")]
[Produces("application/json")]
public class ExportJobControlador : ControllerBase
{
   private readonly ILogger<ExportJobControlador> _logger;
private readonly ILoggerPort _loggerEventGrid;
private readonly ExportJobService _exportJobService;
private readonly ServiceBusService _serviceBusService;

public ExportJobControlador(
    ILogger<ExportJobControlador> logger,
    ILoggerPort loggerEventGrid,
    ExportJobService exportJobService,
    ServiceBusService serviceBusService)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _exportJobService = exportJobService ?? throw new ArgumentNullException(nameof(exportJobService));
        _serviceBusService = serviceBusService ?? throw new ArgumentNullException(nameof(serviceBusService));
    }

    /// <summary>
    /// Crea un nuevo job de exportación asíncrona
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<CrearExportJobResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearJob(
        [FromBody] CrearExportJobRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de job de exportación", new Dictionary<string, string>
            {
                { "TipoReporte", request.TipoReporte.ToString() },
                { "TipoExportacion", request.TipoExportacion.ToString() },
                { "NombreReporte", request.NombreReporte }
            });

            var respuesta = await _exportJobService.CrearJobAsync(request, cancellationToken);

            // Enviar a Service Bus Queue para procesamiento
            await _serviceBusService.EnviarJobParaProcesarAsync(respuesta.JobId, cancellationToken);

            Response.Headers.Append("Location", respuesta.UrlEstado);
            return this.Created(respuesta, "Job de exportación creado exitosamente");
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Error de validación al crear job", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear job de exportación", ex);
            _logger.LogError(ex, "Error al crear job: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al crear el job de exportación");
        }
    }

    /// <summary>
    /// Obtiene el estado de un job de exportación
    /// </summary>
    [HttpGet("{jobId}")]
    [ProducesResponseType(typeof(RespuestaApi<EstadoExportJobResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerEstado(
        [FromRoute] string jobId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var estado = await _exportJobService.ObtenerEstadoAsync(jobId, cancellationToken);

            if (estado == null)
            {
                return this.NotFound("Job no encontrado");
            }

            return this.Ok(estado, "Estado del job obtenido exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener estado del job", ex);
            _logger.LogError(ex, "Error al obtener estado: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el estado del job");
        }
    }
}