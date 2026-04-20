using System;
using System.Collections.Generic;
using Grpc.Core;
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
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Reporte.v2;

/// <summary>
/// Exportación Excel de incentivos por puntos (rutas v2) vía gRPC <c>VentasIncentivosPuntos</c> (misma data que las APIs HTTP de Ventas). Las rutas <c>*-internacional</c> se conservan como alias.
/// </summary>
[Authorize]
[ApiController]
[Route("api/reportes/v2/incentivos")]
[Produces("application/json")]
public class ReporteIncentivosExportacionV2Controlador : ReporteBaseControlador
{
    private const string AuditoriaResumenPuntos = "ResumenIncentivosPuntosExportacion";
    private const string TipoArchivoResumenPuntos = "ResumenIncentivosPuntos";
    private const string AuditoriaDetallePuntosCombinado = "DetalleIncentivosPuntosExportacionCombinada";
    private const string TipoArchivoDetallePuntos = "DetalleIncentivosPuntos";

    private readonly IExportarResumenIncentivosPuntosServicio _exportarResumenPuntos;
    private readonly IExportarDetalleIncentivosPuntosServicio _exportarDetallePuntos;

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
        IExportarResumenIncentivosPuntosServicio exportarResumenPuntos,
        IExportarDetalleIncentivosPuntosServicio exportarDetallePuntos)
        : base(loggerEventGrid, casosDeUso, ejecutorExportacion, ejecutorConsulta, registradorAuditoria, exportService)
    {
        _exportarResumenPuntos = exportarResumenPuntos
            ?? throw new ArgumentNullException(nameof(exportarResumenPuntos));
        _exportarDetallePuntos = exportarDetallePuntos
            ?? throw new ArgumentNullException(nameof(exportarDetallePuntos));
    }

    /// <summary>
    /// Exporta a Excel el resumen de incentivos por puntos (sin paginación; mismo criterio que Ventas <c>api/ventas/v1/incentivos-puntos/resumen-por-mes/consultar</c> vía gRPC).
    /// Incluye la ruta alias <c>resumen-internacional/exportar</c> por compatibilidad con clientes y documentación histórica.
    /// </summary>
    [HttpPost("resumen-puntos/exportar")]
    [HttpPost("resumen-internacional/exportar")]
    [Tags("Incentivos - Resumen por puntos")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarResumenIncentivosPuntos(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TipoExportacion != ExportType.Excel)
            return BadRequest(RespuestaApi.Error(400, MensajeTipoExportacionNoSoportado, (List<string>?)null));
        if (!string.IsNullOrWhiteSpace(request.NombreArchivo) &&
            !request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
            return BadRequest(RespuestaApi.Error(400, MensajeNombreArchivoDebeTenerExtension, (List<string>?)null));

        var nombreArchivo = await RegistradorAuditoria.GenerarNombreArchivoAsync(
            TipoArchivoResumenPuntos,
            null,
            null,
            null,
            cancellationToken).ConfigureAwait(false);
        var requestConNombre = request with { NombreArchivo = nombreArchivo };

        try
        {
            var (archivoBytes, totalRegistros) = await _exportarResumenPuntos
                .ExportarAsync(requestConNombre, cancellationToken)
                .ConfigureAwait(false);
            var filtrosAuditoria = ExtraerFiltrosParaAuditoria(request);
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaResumenPuntos,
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
                    AuditoriaResumenPuntos,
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
        catch (ErrorOperacionException ex) when (ex.InnerException is RpcException rex)
        {
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaResumenPuntos,
                    null,
                    null,
                    nombreArchivo,
                    null,
                    null,
                    ResultadoError,
                    ex.Message),
                cancellationToken).ConfigureAwait(false);
            LoggerEventGrid.Error("Error al exportar resumen incentivos por puntos (gRPC Ventas)", ex);
            return MapearRpcVentasARespuestaExportacion(rex);
        }
        catch (ErrorOperacionException ex)
        {
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaResumenPuntos,
                    null,
                    null,
                    nombreArchivo,
                    null,
                    null,
                    ResultadoError,
                    ex.Message),
                cancellationToken).ConfigureAwait(false);
            LoggerEventGrid.Error("Error al exportar resumen incentivos por puntos", ex);
            var detalle = ex.InnerException != null
                ? new List<string> { ex.InnerException.Message }
                : null;
            return StatusCode(
                StatusCodes.Status502BadGateway,
                RespuestaApi<ExportarReporteRespuestaDto>.Error(
                    StatusCodes.Status502BadGateway,
                    string.IsNullOrWhiteSpace(ex.Message) ? MensajeErrorServidor : ex.Message,
                    detalle));
        }
        catch (Exception ex)
        {
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaResumenPuntos,
                    null,
                    null,
                    nombreArchivo,
                    null,
                    null,
                    ResultadoError,
                    ex.Message),
                cancellationToken).ConfigureAwait(false);
            LoggerEventGrid.Error("Error al exportar resumen incentivos por puntos", ex);
            return StatusCode(500, RespuestaApi.Error(500, MensajeErrorServidor, (List<string>?)null));
        }
    }

    /// <summary>
    /// Exporta a Excel el detalle de incentivos por puntos (listado + detalle por persona; mismas formas de request que el resumen).
    /// Incluye la ruta alias <c>detalle-internacional/exportar</c> por compatibilidad con clientes y documentación histórica.
    /// </summary>
    [HttpPost("detalle-puntos/exportar")]
    [HttpPost("detalle-internacional/exportar")]
    [Tags("Incentivos - Detalle por puntos")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> ExportarDetalleIncentivosPuntos(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default) =>
        ExportarDetallePuntosInterno(request, cancellationToken);

    /// <summary>
    /// Misma exportación que <see cref="ExportarDetalleIncentivosPuntos"/> (rutas históricas <c>exportar-combinado</c>).
    /// </summary>
    [HttpPost("resumen-puntos/exportar-combinado")]
    [Tags("Incentivos - Detalle por puntos")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> ExportarResumenIncentivosPuntosCombinado(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default) =>
        ExportarDetallePuntosInterno(request, cancellationToken);

    private async Task<IActionResult> ExportarDetallePuntosInterno(
        ExportarReporteRequest request,
        CancellationToken cancellationToken)
    {
        if (request.TipoExportacion != ExportType.Excel)
            return BadRequest(RespuestaApi.Error(400, MensajeTipoExportacionNoSoportado, (List<string>?)null));
        if (!string.IsNullOrWhiteSpace(request.NombreArchivo) &&
            !request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
            return BadRequest(RespuestaApi.Error(400, MensajeNombreArchivoDebeTenerExtension, (List<string>?)null));

        var nombreArchivo = await RegistradorAuditoria.GenerarNombreArchivoAsync(
            TipoArchivoDetallePuntos,
            null,
            null,
            null,
            cancellationToken).ConfigureAwait(false);
        var requestConNombre = request with { NombreArchivo = nombreArchivo };

        try
        {
            var (archivoBytes, totalRegistros) = await _exportarDetallePuntos
                .ExportarAsync(requestConNombre, cancellationToken)
                .ConfigureAwait(false);
            var filtrosAuditoria = ExtraerFiltrosParaAuditoria(request);
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaDetallePuntosCombinado,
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
                    AuditoriaDetallePuntosCombinado,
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
        catch (ErrorOperacionException ex) when (ex.InnerException is RpcException rex)
        {
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaDetallePuntosCombinado,
                    null,
                    null,
                    nombreArchivo,
                    null,
                    null,
                    ResultadoError,
                    ex.Message),
                cancellationToken).ConfigureAwait(false);
            LoggerEventGrid.Error("Error al exportar detalle incentivos por puntos (gRPC Ventas)", ex);
            return MapearRpcVentasARespuestaExportacion(rex);
        }
        catch (ErrorOperacionException ex)
        {
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaDetallePuntosCombinado,
                    null,
                    null,
                    nombreArchivo,
                    null,
                    null,
                    ResultadoError,
                    ex.Message),
                cancellationToken).ConfigureAwait(false);
            LoggerEventGrid.Error("Error al exportar detalle incentivos por puntos (combinado)", ex);
            var detalleDetalle = ex.InnerException != null
                ? new List<string> { ex.InnerException.Message }
                : null;
            return StatusCode(
                StatusCodes.Status502BadGateway,
                RespuestaApi<ExportarReporteRespuestaDto>.Error(
                    StatusCodes.Status502BadGateway,
                    string.IsNullOrWhiteSpace(ex.Message) ? MensajeErrorServidor : ex.Message,
                    detalleDetalle));
        }
        catch (Exception ex)
        {
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(
                    AuditoriaDetallePuntosCombinado,
                    null,
                    null,
                    nombreArchivo,
                    null,
                    null,
                    ResultadoError,
                    ex.Message),
                cancellationToken).ConfigureAwait(false);
            LoggerEventGrid.Error("Error al exportar detalle incentivos por puntos (combinado)", ex);
            return StatusCode(500, RespuestaApi.Error(500, MensajeErrorServidor, (List<string>?)null));
        }
    }

    /// <summary>
    /// Mapea errores gRPC del microservicio Ventas a HTTP y <see cref="RespuestaApi{T}"/> con mensaje visible para el cliente.
    /// </summary>
    private static ObjectResult MapearRpcVentasARespuestaExportacion(RpcException rex)
    {
        var status = rex.StatusCode;
        var detalleGrpc = string.IsNullOrWhiteSpace(rex.Status.Detail) ? null : rex.Status.Detail;
        var codigoHttp = status switch
        {
            global::Grpc.Core.StatusCode.InvalidArgument => StatusCodes.Status400BadRequest,
            global::Grpc.Core.StatusCode.PermissionDenied => StatusCodes.Status403Forbidden,
            global::Grpc.Core.StatusCode.Unauthenticated => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status502BadGateway
        };
        var mensaje = status switch
        {
            global::Grpc.Core.StatusCode.InvalidArgument => detalleGrpc ?? "Solicitud inválida hacia Ventas.",
            global::Grpc.Core.StatusCode.PermissionDenied => "No autorizado para consultar incentivos en Ventas.",
            global::Grpc.Core.StatusCode.Unauthenticated => "Autenticación requerida: reenvíe el token Bearer a Reportes para la llamada gRPC a Ventas.",
            _ => detalleGrpc ?? $"Error al comunicarse con Ventas (gRPC {status})."
        };
        var detalleLista = detalleGrpc != null ? new List<string> { detalleGrpc } : null;
        return new ObjectResult(RespuestaApi<ExportarReporteRespuestaDto>.Error(codigoHttp, mensaje, detalleLista))
        {
            StatusCode = codigoHttp
        };
    }
}
