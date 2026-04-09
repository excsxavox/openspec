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
/// Exportación Excel del resumen de incentivos por ventas; datos vía gRPC Ventas (misma solicitud que <c>resumen-incentivos-ventas/consultar</c>).
/// El API de Ventas aplica el orquestador por periodo (mensual, trimestral o anual en meses completos), no solo el cálculo de un mes aislado en este endpoint.
/// </summary>
[Authorize]
[ApiController]
[Route("api/reportes/v2/incentivos/resumen-ventas-mensual")]
[Produces("application/json")]
public class ResumenIncentivosVentasMensualExportacionControlador : ReporteBaseControlador
{
    private const string AuditoriaTipoReporte = "ResumenIncentivosVentasMensualExportacion";
    private const string TipoArchivoExportacion = "ResumenIncentivosVentasMensual";

    private readonly IExportarResumenIncentivosVentasMensualServicio _exportarServicio;

    /// <summary>
    /// Inicializa el controlador de exportación del resumen mensual incentivos por ventas.
    /// </summary>
    public ResumenIncentivosVentasMensualExportacionControlador(
        ILoggerPort loggerEventGrid,
        ReporteCasosDeUsoAgrupados casosDeUso,
        IEjecutorExportacionReporteServicio ejecutorExportacion,
        IEjecutorConsultaReporteServicio ejecutorConsulta,
        IRegistradorAuditoriaExportacion registradorAuditoria,
        ExportService exportService,
        IExportarResumenIncentivosVentasMensualServicio exportarServicio)
        : base(loggerEventGrid, casosDeUso, ejecutorExportacion, ejecutorConsulta, registradorAuditoria, exportService)
    {
        _exportarServicio = exportarServicio ?? throw new ArgumentNullException(nameof(exportarServicio));
    }

    /// <summary>
    /// Exporta a Excel el resumen mensual (sin paginación; mismos filtros que <c>POST api/ventas/v1/resumen-incentivos-ventas/consultar</c> en <c>filtros</c> del body).
    /// </summary>
    [HttpPost("exportar")]
    [Tags("Incentivos - Resumen ventas mensual")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Exportar(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TipoExportacion != ExportType.Excel)
            return BadRequest(RespuestaApi.Error(400, MensajeTipoExportacionNoSoportado, (List<string>?)null));
        if (!string.IsNullOrWhiteSpace(request.NombreArchivo) &&
            !request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
            return BadRequest(RespuestaApi.Error(400, MensajeNombreArchivoDebeTenerExtension, (List<string>?)null));

        var nombreArchivo = await RegistradorAuditoria.GenerarNombreArchivoAsync(
            TipoArchivoExportacion,
            null,
            null,
            null,
            cancellationToken).ConfigureAwait(false);
        var requestConNombre = request with { NombreArchivo = nombreArchivo };

        try
        {
            var (archivoBytes, totalRegistros) = await _exportarServicio
                .ExportarAsync(requestConNombre, cancellationToken)
                .ConfigureAwait(false);
            var filtrosAuditoria = ExtraerFiltrosParaAuditoria(request);
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaTipoReporte,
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
                    AuditoriaTipoReporte,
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
                    AuditoriaTipoReporte,
                    null,
                    null,
                    nombreArchivo,
                    null,
                    null,
                    ResultadoError,
                    ex.Message),
                cancellationToken).ConfigureAwait(false);
            LoggerEventGrid.Error("Error al exportar resumen mensual incentivos por ventas", ex);
            return StatusCode(500, RespuestaApi.Error(500, MensajeErrorServidor, (List<string>?)null));
        }
    }
}
