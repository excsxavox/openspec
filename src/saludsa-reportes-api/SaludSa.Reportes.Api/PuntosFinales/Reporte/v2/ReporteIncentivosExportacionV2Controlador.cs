using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using Reportes.Api.PuntosFinales.Reporte.v1;
using Reportes.Api.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Reporte.v2;

/// <summary>
/// Exportación Excel de incentivos (rutas v2). Incluye resumen internacional vía gRPC Ventas y endpoint reservado para combinación de dos fuentes.
/// </summary>
[Authorize]
[ApiController]
[Route("api/reportes/v2/incentivos")]
[Produces("application/json")]
public class ReporteIncentivosExportacionV2Controlador : ReporteBaseControlador
{
    private const string AuditoriaResumenInternacional = "ResumenIncentivosInternacionalExportacion";
    private const string TipoArchivoResumenInternacional = "ResumenIncentivosInternacional";
    private const string MensajeExportarCombinadoNoImplementado =
        "La exportación combinada (dos APIs) aún no está implementada.";

    private readonly IExportarResumenIncentivosInternacionalServicio _exportarResumenInternacional;

    /// <summary>
    /// Inicializa el controlador v2 de exportación de incentivos.
    /// </summary>
    public ReporteIncentivosExportacionV2Controlador(
        ILoggerPort loggerEventGrid,
        ReporteCasosDeUsoAgrupados casosDeUso,
        IEjecutorExportacionReporteServicio ejecutorExportacion,
        IEjecutorConsultaReporteServicio ejecutorConsulta,
        IRegistradorAuditoriaExportacion registradorAuditoria,
        ExportService exportService,
        IExportarResumenIncentivosInternacionalServicio exportarResumenInternacional)
        : base(loggerEventGrid, casosDeUso, ejecutorExportacion, ejecutorConsulta, registradorAuditoria, exportService)
    {
        _exportarResumenInternacional = exportarResumenInternacional
            ?? throw new ArgumentNullException(nameof(exportarResumenInternacional));
    }

    /// <summary>
    /// Exporta a Excel el resumen de incentivos internacional (sin paginación; mismo criterio de datos que Ventas <c>resumen-incentivos/consultar</c>).
    /// </summary>
    [HttpPost("resumen-internacional/exportar")]
    [Tags("Incentivos - Resumen internacional")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarResumenInternacional(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TipoExportacion != ExportType.Excel)
            return BadRequest(RespuestaApi.Error(400, MensajeTipoExportacionNoSoportado, (List<string>?)null));
        if (!string.IsNullOrWhiteSpace(request.NombreArchivo) &&
            !request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
            return BadRequest(RespuestaApi.Error(400, MensajeNombreArchivoDebeTenerExtension, (List<string>?)null));

        var nombreArchivo = await RegistradorAuditoria.GenerarNombreArchivoAsync(
            TipoArchivoResumenInternacional,
            null,
            null,
            null,
            cancellationToken).ConfigureAwait(false);
        var requestConNombre = request with { NombreArchivo = nombreArchivo };

        try
        {
            var (archivoBytes, totalRegistros) = await _exportarResumenInternacional
                .ExportarAsync(requestConNombre, cancellationToken)
                .ConfigureAwait(false);
            var filtrosAuditoria = ExtraerFiltrosParaAuditoria(request);
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaResumenInternacional,
                    null,
                    filtrosAuditoria,
                    nombreArchivo,
                    archivoBytes.Length,
                    totalRegistros,
                    ResultadoExitoso),
                cancellationToken).ConfigureAwait(false);

            var contenidoBase64 = Convert.ToBase64String(archivoBytes);
            var data = new ExportarReporteRespuestaDto(nombreArchivo, contenidoBase64);
            return Ok(RespuestaApi<ExportarReporteRespuestaDto>.Exito(data, "Exportación exitosa"));
        }
        catch (ArgumentException ex)
        {
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaResumenInternacional,
                    null,
                    null,
                    nombreArchivo,
                    null,
                    null,
                    ResultadoValidacionFallida,
                    ex.Message),
                cancellationToken).ConfigureAwait(false);
            return BadRequest(RespuestaApi.Error(400, ex.Message, (List<string>?)null));
        }
        catch (Exception ex)
        {
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaResumenInternacional,
                    null,
                    null,
                    nombreArchivo,
                    null,
                    null,
                    ResultadoError,
                    ex.Message),
                cancellationToken).ConfigureAwait(false);
            LoggerEventGrid.Error("Error al exportar resumen incentivos internacional", ex);
            return StatusCode(500, RespuestaApi.Error(500, MensajeErrorServidor, (List<string>?)null));
        }
    }

    /// <summary>
    /// Reservado: exportación que combinará dos llamadas (misma forma de request/response que <see cref="ExportarResumenInternacional"/>).
    /// </summary>
    [HttpPost("resumen-internacional/exportar-combinado")]
    [Tags("Incentivos - Resumen internacional")]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status501NotImplemented)]
    public Task<IActionResult> ExportarResumenInternacionalCombinado(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        _ = request;
        _ = cancellationToken;
        return Task.FromResult<IActionResult>(StatusCode(
            StatusCodes.Status501NotImplemented,
            RespuestaApi.Error(501, MensajeExportarCombinadoNoImplementado, (List<string>?)null)));
    }
}
