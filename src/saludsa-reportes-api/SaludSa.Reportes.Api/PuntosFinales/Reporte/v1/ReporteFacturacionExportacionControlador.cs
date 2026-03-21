using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using Reportes.Api.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Reporte.v1;

/// <summary>
/// Controlador de exportación Excel para reportes de facturación (detalle liquidación).
/// </summary>
[Authorize]
[ApiController]
[Route("api/reportes/v1/facturacion")]
[Produces("application/json")]
public class ReporteFacturacionExportacionControlador : ReporteBaseControlador
{
    private const string ReporteDetalleLiquidacionFacturacionAuditoria = "DetalleLiquidacionFacturacion";
    private const string NombreTipoArchivoDetalleLiquidacion = "DetalleLiquidacion";

    private readonly IExportarFacturacionDetalleLiquidacionServicio _exportarDetalleLiquidacionFacturacion;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsorParaReporte;

    /// <summary>
    /// Inicializa el controlador con dependencias compartidas y servicios de exportación.
    /// </summary>
    public ReporteFacturacionExportacionControlador(
        ILoggerPort loggerEventGrid,
        ReporteCasosDeUsoAgrupados casosDeUso,
        IEjecutorExportacionReporteServicio ejecutorExportacion,
        IEjecutorConsultaReporteServicio ejecutorConsulta,
        IRegistradorAuditoriaExportacion registradorAuditoria,
        ExportService exportService,
        IExportarFacturacionDetalleLiquidacionServicio exportarDetalleLiquidacionFacturacion,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsorParaReporte)
        : base(loggerEventGrid, casosDeUso, ejecutorExportacion, ejecutorConsulta, registradorAuditoria, exportService)
    {
        _exportarDetalleLiquidacionFacturacion = exportarDetalleLiquidacionFacturacion ?? throw new ArgumentNullException(nameof(exportarDetalleLiquidacionFacturacion));
        _obtenerDatosSponsorParaReporte = obtenerDatosSponsorParaReporte ?? throw new ArgumentNullException(nameof(obtenerDatosSponsorParaReporte));
    }

    /// <summary>
    /// Exporta un único Excel con resumen de valores, desglose de cobros y hojas tabulares de los reportes de facturación.
    /// Filtros en <c>filtros</c>: mismos que consulta (<c>fechaHasta</c>, <c>fechaDesde</c>, listas opcionales), <c>reportePorProducto</c> (por defecto <c>false</c>),
    /// y opcionalmente <c>todosPorHoja</c> con <c>planesPorHoja</c> para libro multi-pestaña (primera hoja "Consolidado", luego una por plan).
    /// </summary>
    [HttpPost("detalle-liquidacion/exportar")]
    [Tags("Facturación - Detalle liquidación")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarDetalleLiquidacion(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TipoExportacion != ExportType.Excel)
            return BadRequest(RespuestaApi.Error(400, MensajeTipoExportacionNoSoportado, (List<string>?)null));
        if (!string.IsNullOrWhiteSpace(request.NombreArchivo) &&
            !request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
            return BadRequest(RespuestaApi.Error(400, MensajeNombreArchivoDebeTenerExtension, (List<string>?)null));

        var sponsorId = ExtraerSponsorIdDesdeRequestExportacion(request);
        var (nombreSponsor, _) = await _obtenerDatosSponsorParaReporte.ObtenerNombreYLogoAsync(sponsorId, cancellationToken).ConfigureAwait(false);
        var nombreArchivo = await RegistradorAuditoria.GenerarNombreArchivoAsync(
            NombreTipoArchivoDetalleLiquidacion,
            nombreSponsor,
            null,
            null,
            cancellationToken).ConfigureAwait(false);
        var requestConNombre = request with { NombreArchivo = nombreArchivo };

        try
        {
            var (archivoBytes, totalRegistros) = await _exportarDetalleLiquidacionFacturacion.ExportarAsync(requestConNombre, cancellationToken).ConfigureAwait(false);
            var filtrosAuditoria = ExtraerFiltrosParaAuditoria(request);
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    ReporteDetalleLiquidacionFacturacionAuditoria,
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
                    ReporteDetalleLiquidacionFacturacionAuditoria,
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
                    ReporteDetalleLiquidacionFacturacionAuditoria,
                    null,
                    null,
                    nombreArchivo,
                    null,
                    null,
                    ResultadoError,
                    ex.Message),
                cancellationToken).ConfigureAwait(false);
            LoggerEventGrid.Error("Error al exportar detalle liquidación facturación", ex);
            return StatusCode(500, RespuestaApi.Error(500, MensajeErrorServidor, (List<string>?)null));
        }
    }

    /// <summary>
    /// Obtiene el identificador de sponsor desde el request de exportación (propiedad <c>sponsorId</c> o primer elemento de <c>sponsors</c> en filtros).
    /// </summary>
    private static string? ExtraerSponsorIdDesdeRequestExportacion(ExportarReporteRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.SponsorId))
            return request.SponsorId;

        if (request.Filtros.ValueKind != JsonValueKind.Object)
            return null;

        if (request.Filtros.TryGetProperty("sponsors", out var arr) && arr.ValueKind == JsonValueKind.Array && arr.GetArrayLength() > 0)
        {
            var first = arr[0];
            return first.ValueKind == JsonValueKind.Number ? first.GetRawText() : first.GetString();
        }

        if (request.Filtros.TryGetProperty("sponsorId", out var sid))
        {
            var valor = sid.GetString();
            return string.IsNullOrWhiteSpace(valor) ? null : valor;
        }

        return null;
    }
}
