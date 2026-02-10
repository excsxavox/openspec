using System.Text.Json;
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
    private const string ResultadoExitoso = "Exitoso";
    private const string ResultadoValidacionFallida = "ValidacionFallida";
    private const string ResultadoError = "Error";

    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort? _auditoria;
    private readonly ExportJobService _exportJobService;
    private readonly ServiceBusService _serviceBusService;

    public ExportJobControlador(
        ILoggerPort loggerEventGrid,
        IAuditoriaPort? auditoria,
        ExportJobService exportJobService,
        ServiceBusService serviceBusService)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _auditoria = auditoria;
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
            var respuesta = await _exportJobService.CrearJobAsync(request, cancellationToken);

            // Enviar a Service Bus Queue para procesamiento
            await _serviceBusService.EnviarJobParaProcesarAsync(respuesta.JobId, cancellationToken);

            _ = RegistrarAuditoriaExportacionJobAsync(request, respuesta.JobId, request.NombreArchivo, ResultadoExitoso, "Job de exportación asíncrono creado");

            Response.Headers.Append("Location", respuesta.UrlEstado);
            return this.Created(respuesta, "Job de exportación creado exitosamente");
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaExportacionJobAsync(request, null, request.NombreArchivo, ResultadoValidacionFallida, ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaExportacionJobAsync(request, null, request.NombreArchivo, ResultadoError, ex.Message);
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
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el estado del job");
        }
    }

    /// <summary>
    /// Registra auditoría para creación de job de exportación (exportación asíncrona).
    /// Método asíncrono que se ejecuta en fire-and-forget para no bloquear el flujo principal.
    /// </summary>
    private async Task RegistrarAuditoriaExportacionJobAsync(
        CrearExportJobRequest request,
        string? jobId,
        string nombreArchivo,
        string resultadoOperacion,
        string? mensajeDetalle = null)
    {
        if (_auditoria == null || request == null)
        {
            return;
        }


        string tipoReporte = request.TipoReporte.ToString() ?? string.Empty;

        string? filtrosAplicados = null;
        var filtrosValueKind = request.Filtros.ValueKind;
        if (filtrosValueKind != JsonValueKind.Null && 
            filtrosValueKind != JsonValueKind.Undefined &&
            (filtrosValueKind == JsonValueKind.Object || 
             filtrosValueKind == JsonValueKind.Array ||
             filtrosValueKind == JsonValueKind.String ||
             filtrosValueKind == JsonValueKind.Number ||
             filtrosValueKind == JsonValueKind.True ||
             filtrosValueKind == JsonValueKind.False))
        {
            filtrosAplicados = request.Filtros.GetRawText();
        }

        var evento = new ReporteEvento
        {
            TipoReporte = tipoReporte,
            Subreporte = null,
            Accion = "Exportar",
            FiltrosAplicados = filtrosAplicados,
            NombreArchivo = nombreArchivo ?? string.Empty,
            TamanoArchivoBytes = null,
            ResultadoOperacion = resultadoOperacion,
            MensajeDetalle = mensajeDetalle ?? (jobId != null ? "Job asíncrono creado" : null)
        };
        
        await _auditoria.RegistrarEventoAsync(evento);
    }
}