using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Servicios;
using Reportes.Aplicacion.Puertos;
using Reportes.Api.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;

namespace Reportes.Api.PuntosFinales.Reporte.v1;

/// <summary>
/// Controlador para reportes operativos (Alertas, Movimiento de Agencias, Siniestros, Liquidación Resumen).
/// </summary>
[Authorize]
[ApiController]
[ValidarPaginacion]
[Route("api/reportes/v1")]
[Produces("application/json")]
public class ReporteOperativoControlador : ReporteBaseControlador
{
    /// <summary>
    /// Opciones JSON para serializar filtros de exportación; deben coincidir con las usadas en ExportService al deserializar (camelCase y enums como string).
    /// </summary>
    private static readonly JsonSerializerOptions ExportarFiltrosJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        AllowTrailingCommas = true
    };

    private const string ReporteAlertas = "Alertas";
    private const string ReporteMovimientoAgencias = "MovimientoAgencias";
    private const string ReporteSiniestros = "Siniestros";
    private const string ReporteRequerimientos = "Requerimientos";
    private const string ReporteLiquidacionResumen = "LiquidacionResumen";
    private const string ReporteLiquidacionMensualProducto = "LiquidacionMensualProducto";
    private const string ReporteLiquidacionDistribucionPrimas = "LiquidacionDistribucionPrimas";
    private const string ReporteLiquidacion = "ReporteLiquidacion";

    /// <summary>
    /// Nombre del tipo de reporte de alertas para el archivo exportado (incluye "y" en Cuotas 0 y 1).
    /// </summary>
    private static string NombreTipoReporteAlertasParaArchivo(TipoReporteAlertas tipo) => tipo switch
    {
        TipoReporteAlertas.Reventas => "Reventa",
        TipoReporteAlertas.CancelacionesCuota01 => "CancelacionesCuotas0y1",
        TipoReporteAlertas.CancelacionesVendedor => "CancelacionVendedores",
        TipoReporteAlertas.Devoluciones => "Devoluciones",
        _ => tipo.ToString()
    };

    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly IExportarReporteLiquidacionCompletoServicio _exportarReporteLiquidacionCompleto;

    /// <summary>
    /// Inicializa el controlador con dependencias compartidas.
    /// </summary>
    public ReporteOperativoControlador(
        ILoggerPort loggerEventGrid,
        ReporteCasosDeUsoAgrupados casosDeUso,
        IEjecutorExportacionReporteServicio ejecutorExportacion,
        IEjecutorConsultaReporteServicio ejecutorConsulta,
        IRegistradorAuditoriaExportacion registradorAuditoria,
        ExportService exportService,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsor,
        IExportarReporteLiquidacionCompletoServicio exportarReporteLiquidacionCompleto)
        : base(loggerEventGrid, casosDeUso, ejecutorExportacion, ejecutorConsulta, registradorAuditoria, exportService)
    {
        _obtenerDatosSponsor = obtenerDatosSponsor ?? throw new ArgumentNullException(nameof(obtenerDatosSponsor));
        _exportarReporteLiquidacionCompleto = exportarReporteLiquidacionCompleto ?? throw new ArgumentNullException(nameof(exportarReporteLiquidacionCompleto));
    }

    #region Endpoints - Reporte de Alertas

    /// <summary>
    /// Obtiene las opciones disponibles para los filtros del Reporte de Alertas
    /// </summary>
    [HttpGet("alertas/filtros")]
    [ProducesResponseType(typeof(RespuestaApi<ReporteAlertasFiltrosDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerFiltrosAlertas(
        CancellationToken cancellationToken = default)
    {
        try
        {
            LoggerEventGrid.Info("Consulta de filtros de alertas", new Dictionary<string, string>
            {
                { ClaveReporte, ReporteAlertas },
                { ClaveAccion, AccionObtenerFiltros }
            });

            var filtros = await CasosDeUso.Alertas.ObtenerFiltros.EjecutarAsync(cancellationToken);

            return this.Ok(filtros, "Filtros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            LoggerEventGrid.Error("Error al obtener filtros de alertas", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Endpoint UNIFICADO para consultar cualquier tipo de Reporte de Alertas.
    /// El tipo de reporte se especifica mediante el campo OBLIGATORIO "tipoReporte" en el body.
    /// Códigos válidos: "REVENTAS", "CANCELACIONES_CUOTA_01", "CANCELACIONES_VENDEDOR", "DEVOLUCIONES"
    /// </summary>
    [HttpPost("alertas/consultar")]
    [Tags("Reporte Alertas")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<object>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<object>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteAlertasUnificado(
        [FromBody] ReporteAlertasConsultaUnificadoRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request == null)
            {
                _ = RegistradorAuditoria.RegistrarConsultaAsync(ReporteAlertas, null, null, null, ResultadoValidacionFallida, MensajeRequestRequerido, cancellationToken);
                return this.BadRequest(MensajeRequestRequerido);
            }

            if (!ModelState.IsValid)
            {
                var mensajeModelState = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                if (string.IsNullOrWhiteSpace(mensajeModelState)) mensajeModelState = "Error de validación";
                _ = RegistradorAuditoria.RegistrarConsultaAsync(ReporteAlertas, request.TipoReporte.ToString(), request, null, ResultadoValidacionFallida, mensajeModelState, cancellationToken);
                return this.BadRequest(mensajeModelState);
            }

            var resultado = request.TipoReporte switch
            {
                TipoReporteAlertas.Reventas => await ConsultarReventasUnificado(request, pagina, tamanoPagina, cancellationToken),
                TipoReporteAlertas.CancelacionesCuota01 => await ConsultarCancelacionesCuota01Unificado(request, pagina, tamanoPagina, cancellationToken),
                TipoReporteAlertas.CancelacionesVendedor => await ConsultarCancelacionesVendedorUnificado(request, pagina, tamanoPagina, cancellationToken),
                TipoReporteAlertas.Devoluciones => await ConsultarDevolucionesUnificado(request, pagina, tamanoPagina, cancellationToken),
                _ => null as IActionResult
            };

            if (resultado == null)
            {
                _ = RegistradorAuditoria.RegistrarConsultaAsync(ReporteAlertas, request.TipoReporte.ToString(), request, null, ResultadoValidacionFallida, $"Tipo de reporte '{request.TipoReporte}' no es válido", cancellationToken);
                return this.BadRequest($"Tipo de reporte '{request.TipoReporte}' no es válido");
            }

            if (resultado is OkObjectResult)
            {
                var totalRegistros = ExtraerTotalRegistros(resultado);
                _ = RegistradorAuditoria.RegistrarConsultaAsync(ReporteAlertas, request.TipoReporte.ToString(), request, totalRegistros, ResultadoExitoso, null, cancellationToken);
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            _ = RegistradorAuditoria.RegistrarConsultaAsync(ReporteAlertas, request?.TipoReporte.ToString(), request, null, ResultadoValidacionFallida, ex.Message, cancellationToken);
            LoggerEventGrid.Warning("Validacion fallida en consulta unificada de alertas", new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { ClaveTipoReporte, request?.TipoReporte.ToString() ?? "null" }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistradorAuditoria.RegistrarConsultaAsync(ReporteAlertas, request?.TipoReporte.ToString(), request, null, ResultadoError, ex.Message, cancellationToken);
            LoggerEventGrid.Error("Error al consultar reporte de alertas unificado", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { ClaveTipoReporte, request?.TipoReporte.ToString() ?? "null" }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Exporta cualquier tipo de Reporte de Alertas a Excel.
    /// El tipo de reporte se especifica mediante el campo tipoReporte en el body.
    /// </summary>
    [HttpPost("alertas/exportar")]
    [Tags("Reporte Alertas")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteAlertasUnificado(
        [FromBody] ExportarReporteAlertasUnificadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request == null)
            {
                _ = RegistrarAuditoriaExportacionDesdeRequestAsync(CrearRequestAuditoriaValidacionFallida(ReporteAlertas, "null", null, null, MensajeRequestRequerido), cancellationToken);
                return this.BadRequest(MensajeRequestRequerido);
            }

            // Obtener nombre del sponsor para el nombre del archivo (igual que en otros reportes)
            var sponsorIdAlertas = !string.IsNullOrWhiteSpace(request.SponsorId)
                ? request.SponsorId
                : request.Filtros?.Sponsors?.FirstOrDefault();
            var (nombreSponsorAlertas, _) = await _obtenerDatosSponsor.ObtenerNombreYLogoAsync(sponsorIdAlertas, cancellationToken);
            request = request with { NombreArchivo = await RegistradorAuditoria.GenerarNombreArchivoAsync("Alertas" + NombreTipoReporteAlertasParaArchivo(request.TipoReporte), nombreSponsorAlertas, cancellationToken: cancellationToken) };
            LoggerEventGrid.Info("Exportación de reporte de alertas unificado iniciada", new Dictionary<string, string>
            {
                { ClaveReporte, request.TipoReporte.ToString() },
                { ClaveAccion, AccionExportar },
                { ClaveFormato, request.TipoExportacion.ToString() },
                { ClaveNombreArchivo, request.NombreArchivo }
            });

            if (request.TipoExportacion != ExportType.Excel)
            {
                _ = RegistrarAuditoriaExportacionDesdeRequestAsync(CrearRequestAuditoriaValidacionFallida(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, "Tipo de exportación no soportado"), cancellationToken);
                return this.BadRequest(MensajeTipoExportacionNoSoportado);
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                _ = RegistrarAuditoriaExportacionDesdeRequestAsync(CrearRequestAuditoriaValidacionFallida(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, null, "Nombre de archivo requerido"), cancellationToken);
                return this.BadRequest(MensajeNombreArchivoRequerido);
            }

            if (!request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
            {
                _ = RegistrarAuditoriaExportacionDesdeRequestAsync(CrearRequestAuditoriaValidacionFallida(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, "Extensión de archivo inválida"), cancellationToken);
                return this.BadRequest(MensajeNombreArchivoDebeTenerExtension);
            }

            var (resultado, cantidadRegistros, tamanoBytes) = await (request.TipoReporte switch
            {
                TipoReporteAlertas.Reventas => ExportarReventasUnificado(request, cancellationToken),
                TipoReporteAlertas.CancelacionesCuota01 => ExportarCancelacionesCuota01Unificado(request, cancellationToken),
                TipoReporteAlertas.CancelacionesVendedor => ExportarCancelacionesVendedorUnificado(request, cancellationToken),
                TipoReporteAlertas.Devoluciones => ExportarDevolucionesUnificado(request, cancellationToken),
                _ => Task.FromResult<(IActionResult, int, int)>((this.BadRequest($"Tipo de reporte '{request.TipoReporte}' no es válido"), 0, 0))
            });

            if (resultado is OkObjectResult)
            {
                _ = RegistrarAuditoriaExportacionDesdeRequestAsync(CrearRequestAuditoriaExitoso(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, tamanoBytes, cantidadRegistros), cancellationToken);
            }
            else if (resultado is BadRequestObjectResult)
            {
                _ = RegistrarAuditoriaExportacionDesdeRequestAsync(CrearRequestAuditoriaValidacionFallida(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, "Tipo de reporte no válido"), cancellationToken);
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaExportacionDesdeRequestAsync(CrearRequestAuditoriaValidacionFallida(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, ex.Message), cancellationToken);
            LoggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { ClaveTipoReporte, request.TipoReporte.ToString() }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaExportacionDesdeRequestAsync(CrearRequestAuditoriaError(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, ex.Message), cancellationToken);
            LoggerEventGrid.Error("Error al exportar reporte de alertas unificado", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { ClaveTipoReporte, request.TipoReporte.ToString() }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    #endregion

    #region Endpoints - Reporte de Movimiento de Agencias

    /// <summary>
    /// Consulta el Reporte de Movimiento de Agencias con los filtros especificados. Y parametros de paginación opcionales.
    /// </summary>
    [HttpPost("movimiento-agencias/consultar")]
    [Tags("Reporte Movimiento Agencias")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteMovimientoAgenciasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteMovimientoAgenciasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteMovimientoAgencias(
        [FromBody] ReporteMovimientoAgenciasConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.MovimientoAgencias.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "movimiento de agencias",
            ReporteMovimientoAgencias,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Exporta el Reporte de Movimiento de Agencias a Excel
    /// </summary>
    [HttpPost("movimiento-agencias/exportar")]
    [Tags("Reporte Movimiento Agencias")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteMovimientoAgencias(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorExportacion.EjecutarAsync<ReporteMovimientoAgenciasExportarRequest, ReporteMovimientoAgenciasItemDto>(
            request,
            TipoReporte.MovimientoAgencias,
            "Movimiento de Agencias",
            ReporteMovimientoAgencias,
            cancellationToken);
    }

    #endregion

    #region Endpoints - Reporte de Siniestros

    /// <summary>
    /// Consulta el Reporte de Siniestros con los filtros especificados. Y parametros de paginación opcionales.
    /// </summary>
    [HttpPost("siniestros/consultar")]
    [Tags("Siniestros")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteSiniestrosItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteSiniestrosItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteSiniestros(
        [FromBody] ReporteSiniestrosConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            async (req, pag, tamPag, ct) => await CasosDeUso.Siniestros.ConsultarSiniestros.EjecutarAsync(req, pag, tamPag, ct),
            "Reporte de Siniestros",
            ReporteSiniestros,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Exporta el Reporte de Siniestros a Excel
    /// </summary>
    [HttpPost("siniestros/exportar")]
    [Tags("Siniestros")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteSiniestros(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorExportacion.EjecutarAsync<ReporteSiniestrosExportarRequest, ReporteSiniestrosItemDto>(
            request,
            TipoReporte.Siniestros,
            "Reporte de Siniestros",
            ReporteSiniestros,
            cancellationToken);
    }

    #endregion

    #region Endpoints - Reporte de Requerimientos

    /// <summary>
    /// Consulta el Reporte de Requerimientos con los filtros especificados. Y parametros de paginación opcionales.
    /// </summary>
    [HttpPost("requerimientos/consultar")]
    [Tags("Reporte Requerimientos")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteRequerimientosItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteRequerimientosItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteRequerimientos(
        [FromBody] ReporteRequerimientosConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Requerimientos.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "requerimientos",
            ReporteRequerimientos,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// [DIAGNÓSTICO] Prueba cada tabla/columna del flujo de Requerimientos para aislar el error "String to Int16".
    /// Ejecutar con POST sin body. Eliminar cuando se resuelva el problema.
    /// </summary>
    [HttpPost("requerimientos/diagnostico-cast")]
    [Tags("Reporte Requerimientos")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DiagnosticoRequerimientosCast(
        CancellationToken cancellationToken = default)
    {
        var resultado = await CasosDeUso.Requerimientos.Consultar.EjecutarDiagnosticoCastAsync(cancellationToken);
        return this.Ok(resultado, "Diagnóstico ejecutado");
    }

    /// <summary>
    /// Exporta el Reporte de Requerimientos a Excel
    /// </summary>
    [HttpPost("requerimientos/exportar")]
    [Tags("Reporte Requerimientos")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteRequerimientos(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorExportacion.EjecutarAsync<ReporteRequerimientosExportarRequest, ReporteRequerimientosItemDto>(
            request,
            TipoReporte.Requerimientos,
            "Reporte de Requerimientos",
            ReporteRequerimientos,
            cancellationToken);
    }

    #endregion

    #region Endpoints - Reporte de Liquidación Resumen

    /// <summary>
    /// Consulta el Reporte de Liquidación Resumen para el período año-mes indicado. Soporta paginación opcional.
    /// </summary>
    [HttpPost("liquidacion-resumen/consultar")]
    [Tags("Reporte Liquidación Resumen")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteLiquidacionResumenItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteLiquidacionResumenItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteLiquidacionResumen(
        [FromBody] ReporteLiquidacionResumenConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.LiquidacionResumen.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "Reporte de Liquidación Resumen",
            ReporteLiquidacionResumen,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Consulta el Reporte de Liquidación Mensual por Producto para el período año-mes indicado. Soporta paginación opcional.
    /// </summary>
    [HttpPost("liquidacion-mensual-producto/consultar")]
    [Tags("Reporte Liquidación Mensual Producto")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteLiquidacionMensualProductoItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteLiquidacionMensualProductoItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteLiquidacionMensualProducto(
        [FromBody] ReporteLiquidacionMensualProductoConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.LiquidacionMensualProducto.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "Reporte de Liquidación Mensual por Producto",
            ReporteLiquidacionMensualProducto,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Consulta el Reporte de Liquidación Distribución de Primas para el período año-mes indicado. Soporta paginación opcional.
    /// </summary>
    [HttpPost("liquidacion-distribucion-primas/consultar")]
    [Tags("Reporte Liquidación Distribución Primas")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteLiquidacionDistribucionPrimasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteLiquidacionDistribucionPrimasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteLiquidacionDistribucionPrimas(
        [FromBody] ReporteLiquidacionDistribucionPrimasConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.LiquidacionDistribucionPrimas.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "Reporte de Liquidación Distribución de Primas",
            ReporteLiquidacionDistribucionPrimas,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Exporta en un único documento Excel los tres reportes de liquidación (Resumen, Mensual Producto y Distribución de Primas) para el período año-mes indicado.
    /// </summary>
    [HttpPost("reporte-liquidacion-exportar")]
    [Tags("Reporte Liquidación")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteLiquidacion(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TipoExportacion != ExportType.Excel)
            return BadRequest(RespuestaApi.Error(400, MensajeTipoExportacionNoSoportado, (List<string>?)null));
        if (!string.IsNullOrWhiteSpace(request.NombreArchivo) &&
            !request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
            return BadRequest(RespuestaApi.Error(400, MensajeNombreArchivoDebeTenerExtension, (List<string>?)null));

        var nombreArchivo = await RegistradorAuditoria.GenerarNombreArchivoAsync(ReporteLiquidacion, null, null, null, cancellationToken);
        var requestConNombre = request with { NombreArchivo = nombreArchivo };

        try
        {
            var (archivoBytes, totalRegistros) = await _exportarReporteLiquidacionCompleto.ExportarAsync(requestConNombre, cancellationToken);
            var filtrosAuditoria = request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined
                ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText())
                : null;
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(ReporteLiquidacion, null, filtrosAuditoria, nombreArchivo, archivoBytes.Length, totalRegistros, ResultadoExitoso),
                cancellationToken);

            var contenidoBase64 = Convert.ToBase64String(archivoBytes);
            var data = new ExportarReporteRespuestaDto(nombreArchivo, contenidoBase64);
            return Ok(RespuestaApi<ExportarReporteRespuestaDto>.Exito(data, "Exportación exitosa"));
        }
        catch (ArgumentException ex)
        {
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(ReporteLiquidacion, null, null, nombreArchivo, null, null, ResultadoValidacionFallida, ex.Message),
                cancellationToken);
            return BadRequest(RespuestaApi.Error(400, ex.Message, (List<string>?)null));
        }
        catch (Exception ex)
        {
            await RegistradorAuditoria.RegistrarAsync(
                new RegistrarAuditoriaExportacionRequest(ReporteLiquidacion, null, null, nombreArchivo, null, null, ResultadoError, ex.Message),
                cancellationToken);
            LoggerEventGrid.Error("Error al exportar reporte liquidación completo", ex);
            return StatusCode(500, RespuestaApi.Error(500, MensajeErrorServidor, (List<string>?)null));
        }
    }

    #endregion

    #region Métodos auxiliares para endpoints unificados de alertas

    private async Task<IActionResult> ConsultarReventasUnificado(
        ReporteAlertasConsultaUnificadoRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        var requestEspecifico = CrearRequestReventas(request);
        var respuestaRepositorio = await CasosDeUso.Alertas.ConsultarReventas.EjecutarAsync(
            requestEspecifico,
            pagina,
            tamanoPagina,
            cancellationToken);
        return this.RespuestaDesdeRepositorio(respuestaRepositorio);
    }

    private async Task<IActionResult> ConsultarCancelacionesCuota01Unificado(
        ReporteAlertasConsultaUnificadoRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        var requestEspecifico = CrearRequestCancelacionesCuota01(request);
        var respuestaRepositorio = await CasosDeUso.Alertas.ConsultarCancelacionesCuota01.EjecutarAsync(
            requestEspecifico,
            pagina,
            tamanoPagina,
            cancellationToken);
        return this.RespuestaDesdeRepositorio(respuestaRepositorio);
    }

    private async Task<IActionResult> ConsultarCancelacionesVendedorUnificado(
        ReporteAlertasConsultaUnificadoRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        var requestEspecifico = CrearRequestCancelacionesVendedor(request);
        var respuestaRepositorio = await CasosDeUso.Alertas.ConsultarCancelacionesVendedor.EjecutarAsync(
            requestEspecifico,
            pagina,
            tamanoPagina,
            cancellationToken);
        return this.RespuestaDesdeRepositorio(respuestaRepositorio);
    }

    private async Task<IActionResult> ConsultarDevolucionesUnificado(
        ReporteAlertasConsultaUnificadoRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        var requestEspecifico = CrearRequestDevoluciones(request);
        var respuestaRepositorio = await CasosDeUso.Alertas.ConsultarDevoluciones.EjecutarAsync(
            requestEspecifico,
            pagina,
            tamanoPagina,
            cancellationToken);
        return this.RespuestaDesdeRepositorio(respuestaRepositorio);
    }

    private static TipoReporte MapearTipoReporteAlertasATipoReporte(TipoReporteAlertas tipoReporteAlertas)
    {
        return tipoReporteAlertas switch
        {
            TipoReporteAlertas.Reventas => TipoReporte.AlertasReventas,
            TipoReporteAlertas.CancelacionesCuota01 => TipoReporte.AlertasCancelacionesCuota01,
            TipoReporteAlertas.CancelacionesVendedor => TipoReporte.AlertasCancelacionesVendedor,
            TipoReporteAlertas.Devoluciones => TipoReporte.AlertasDevoluciones,
            _ => throw new ArgumentException($"Tipo de reporte de alertas '{tipoReporteAlertas}' no es válido")
        };
    }

    private static ReporteAlertasReventasConsultaRequest CrearRequestReventas(ReporteAlertasConsultaUnificadoRequest request)
    {
        return new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            request.FechaHasta,
            request.FechaDesde,
            request.Sponsors,
            request.GruposProducto,
            request.Productos,
            request.Planes)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };
    }

    private static ReporteAlertasCancelacionesCuota01ConsultaRequest CrearRequestCancelacionesCuota01(ReporteAlertasConsultaUnificadoRequest request)
    {
        return new ReporteAlertasCancelacionesCuota01ConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesCuota01,
            request.FechaHasta,
            request.FechaDesde,
            request.Sponsors,
            request.GruposProducto,
            request.Productos,
            request.Planes)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };
    }

    private static ReporteAlertasCancelacionesVendedorConsultaRequest CrearRequestCancelacionesVendedor(ReporteAlertasConsultaUnificadoRequest request)
    {
        return new ReporteAlertasCancelacionesVendedorConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            request.FechaHasta,
            request.FechaDesde,
            request.Sponsors,
            request.GruposProducto,
            request.Productos,
            request.Planes,
            request.Vendedores)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };
    }

    private static ReporteAlertasDevolucionesConsultaRequest CrearRequestDevoluciones(ReporteAlertasConsultaUnificadoRequest request)
    {
        return new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            request.FechaHasta,
            request.FechaDesde,
            request.Sponsors,
            request.GruposProducto,
            request.Productos,
            request.Planes)
        {
            FiltrosDinamicos = request.FiltrosDinamicos
        };
    }

    private async Task<(IActionResult Result, int CantidadRegistros, int TamanoBytes)> ExportarReventasUnificado(
        ExportarReporteAlertasUnificadoRequest request,
        CancellationToken cancellationToken)
    {
        var filtrosEspecificos = CrearFiltrosExportarReventas(request.Filtros);
        var tipoReporte = MapearTipoReporteAlertasATipoReporte(TipoReporteAlertas.Reventas);
        return await ExportarReporteGenerico(
            filtrosEspecificos,
            tipoReporte,
            request,
            cancellationToken);
    }

    private async Task<(IActionResult Result, int CantidadRegistros, int TamanoBytes)> ExportarCancelacionesCuota01Unificado(
        ExportarReporteAlertasUnificadoRequest request,
        CancellationToken cancellationToken)
    {
        var filtrosEspecificos = CrearFiltrosExportarCancelacionesCuota01(request.Filtros);
        var tipoReporte = MapearTipoReporteAlertasATipoReporte(TipoReporteAlertas.CancelacionesCuota01);
        return await ExportarReporteGenerico(
            filtrosEspecificos,
            tipoReporte,
            request,
            cancellationToken);
    }

    private async Task<(IActionResult Result, int CantidadRegistros, int TamanoBytes)> ExportarCancelacionesVendedorUnificado(
        ExportarReporteAlertasUnificadoRequest request,
        CancellationToken cancellationToken)
    {
        var filtrosEspecificos = CrearFiltrosExportarCancelacionesVendedor(request.Filtros);
        var tipoReporte = MapearTipoReporteAlertasATipoReporte(TipoReporteAlertas.CancelacionesVendedor);
        return await ExportarReporteGenerico(
            filtrosEspecificos,
            tipoReporte,
            request,
            cancellationToken);
    }

    private async Task<(IActionResult Result, int CantidadRegistros, int TamanoBytes)> ExportarDevolucionesUnificado(
        ExportarReporteAlertasUnificadoRequest request,
        CancellationToken cancellationToken)
    {
        var filtrosEspecificos = CrearFiltrosExportarDevoluciones(request.Filtros);
        var tipoReporte = MapearTipoReporteAlertasATipoReporte(TipoReporteAlertas.Devoluciones);
        return await ExportarReporteGenerico(
            filtrosEspecificos,
            tipoReporte,
            request,
            cancellationToken);
    }

    private async Task<(IActionResult Result, int CantidadRegistros, int TamanoBytes)> ExportarReporteGenerico(
        object filtrosEspecificos,
        TipoReporte tipoReporte,
        ExportarReporteAlertasUnificadoRequest request,
        CancellationToken cancellationToken)
    {
        var exportRequest = new ExportarReporteRequest(
            request.TipoExportacion,
            request.NombreReporte,
            request.NombreArchivo,
            JsonSerializer.SerializeToElement(filtrosEspecificos, ExportarFiltrosJsonOptions),
            request.SponsorId,
            request.ColumnMappings);

        var (archivoBytes, cantidadRegistros) = tipoReporte switch
        {
            TipoReporte.AlertasReventas => await ExportService.ExportAsync<ReporteAlertasReventasExportarRequest, ReporteAlertasReventasItemDto>(
                tipoReporte, exportRequest, cancellationToken),
            TipoReporte.AlertasCancelacionesCuota01 => await ExportService.ExportAsync<ReporteAlertasCancelacionesCuota01ExportarRequest, ReporteAlertasCancelacionesCuota01ItemDto>(
                tipoReporte, exportRequest, cancellationToken),
            TipoReporte.AlertasCancelacionesVendedor => await ExportService.ExportAsync<ReporteAlertasCancelacionesVendedorExportarRequest, ReporteAlertasCancelacionesVendedorItemDto>(
                tipoReporte, exportRequest, cancellationToken),
            TipoReporte.AlertasDevoluciones => await ExportService.ExportAsync<ReporteAlertasDevolucionesExportarRequest, ReporteAlertasDevolucionesItemDto>(
                tipoReporte, exportRequest, cancellationToken),
            _ => throw new NotSupportedException($"Tipo de reporte '{tipoReporte}' no soportado para exportación")
        };

        var contenidoBase64 = Convert.ToBase64String(archivoBytes);
        var data = new ExportarReporteRespuestaDto(request.NombreArchivo, contenidoBase64);
        var resultado = Ok(RespuestaApi<ExportarReporteRespuestaDto>.Exito(data, "Exportación exitosa"));
        return (resultado, cantidadRegistros, archivoBytes.Length);
    }

    private static ReporteAlertasReventasExportarRequest CrearFiltrosExportarReventas(ReporteAlertasExportarUnificadoRequest filtros)
    {
        return new ReporteAlertasReventasExportarRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            filtros.FechaHasta,
            filtros.FechaDesde,
            filtros.Sponsors,
            filtros.GruposProducto,
            filtros.Productos,
            filtros.Planes)
        {
            FiltrosDinamicos = filtros.FiltrosDinamicos
        };
    }

    private static ReporteAlertasCancelacionesCuota01ExportarRequest CrearFiltrosExportarCancelacionesCuota01(ReporteAlertasExportarUnificadoRequest filtros)
    {
        return new ReporteAlertasCancelacionesCuota01ExportarRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesCuota01,
            filtros.FechaHasta,
            filtros.FechaDesde,
            filtros.Sponsors,
            filtros.GruposProducto,
            filtros.Productos,
            filtros.Planes)
        {
            FiltrosDinamicos = filtros.FiltrosDinamicos
        };
    }

    private static ReporteAlertasCancelacionesVendedorExportarRequest CrearFiltrosExportarCancelacionesVendedor(ReporteAlertasExportarUnificadoRequest filtros)
    {
        return new ReporteAlertasCancelacionesVendedorExportarRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            filtros.FechaHasta,
            filtros.FechaDesde,
            filtros.Sponsors,
            filtros.GruposProducto,
            filtros.Productos,
            filtros.Planes,
            filtros.Vendedores)
        {
            FiltrosDinamicos = filtros.FiltrosDinamicos
        };
    }

    private static ReporteAlertasDevolucionesExportarRequest CrearFiltrosExportarDevoluciones(ReporteAlertasExportarUnificadoRequest filtros)
    {
        return new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            filtros.FechaHasta,
            filtros.FechaDesde,
            filtros.Sponsors,
            filtros.GruposProducto,
            filtros.Productos,
            filtros.Planes)
        {
            FiltrosDinamicos = filtros.FiltrosDinamicos
        };
    }

    #endregion
}
