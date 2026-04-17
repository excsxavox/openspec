using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Servicios;
using Reportes.Aplicacion.Puertos;
using Reportes.Api.Servicios;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Aplicacion.Filtros;

namespace Reportes.Api.PuntosFinales.Reporte.v1;

/// <summary>
/// Controlador para reportes de ventas (Ventas, Totales, Cancelaciones, Ventas y Desempeño, Cuotas Cobradas).
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/reportes/v1")]
[Produces("application/json")]
public class ReporteVentasControlador : ReporteBaseControlador
{
    private const string ReporteVentas = "Ventas";
    private const string ReporteTotales = "Totales";
    private const string ReporteCancelaciones = "Cancelaciones";
    private const string ReporteVentasDesempeno = "VentasDesempeno";
    private const string ReporteCuotasCobradas = "CuotasCobradas";
    private const string ReporteDetallePagos = "DetallePagos";
    private const string ReporteDetallePagosGrupales = "DetallePagosGrupales";

    /// <summary>
    /// Inicializa el controlador con dependencias compartidas.
    /// </summary>
    public ReporteVentasControlador(
        ILoggerPort loggerEventGrid,
        ReporteCasosDeUsoAgrupados casosDeUso,
        IEjecutorExportacionReporteServicio ejecutorExportacion,
        IEjecutorConsultaReporteServicio ejecutorConsulta,
        IRegistradorAuditoriaExportacion registradorAuditoria,
        ExportService exportService)
        : base(loggerEventGrid, casosDeUso, ejecutorExportacion, ejecutorConsulta, registradorAuditoria, exportService)
    {
    }

    #region Endpoints - Reporte de Ventas

    /// <summary>
    /// Consulta el Reporte de Ventas con los filtros especificados. Y parametros de paginación opcionales.
    /// </summary>
    [HttpPost("ventas/consultar")]
    [Tags("Reporte Ventas")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteVentasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteVentasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteVentas(
        [FromBody] ReporteVentasConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Ventas.ConsultarVentas.EjecutarAsync(req, pag, tamPag, ct),
            "ventas",
            ReporteVentas,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Exporta el Reporte de Ventas a Excel
    /// </summary>
    [HttpPost("ventas/exportar")]
    [Tags("Reporte Ventas")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteVentas(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorExportacion.EjecutarAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(
            request,
            TipoReporte.Ventas,
            ReporteVentas,
            ReporteVentas,
            cancellationToken);
    }
    #endregion

    #region Endpoints - Reporte Total

    /// <summary>
    /// Consulta el Reporte Total con los filtros especificados. Y parametros de paginación opcionales.
    /// </summary>
    [HttpPost("totales/consultar")]
    [Tags("Reporte Totales")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteTotalItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteTotalItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteTotales(
        [FromBody] ReporteTotalConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            async (req, pag, tamPag, ct) =>
            {
                if ((pag.HasValue && !tamPag.HasValue) || (!pag.HasValue && tamPag.HasValue))
                    throw new ArgumentException("Si se proporciona paginación, ambos parámetros 'pagina' y 'tamanoPagina' son requeridos");
                var respuesta = await CasosDeUso.Ventas.ConsultarTotales.EjecutarAsync(req, pag ?? 1, tamPag ?? int.MaxValue, ct);
                return new RespuestaConsultaRepositorio<ReporteTotalItemDto>(respuesta.Datos, respuesta.Paginado.TotalRegistros, pag, tamPag);
            },
            "totales",
            ReporteTotales,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Exporta el Reporte Total a Excel
    /// </summary>
    [HttpPost("totales/exportar")]
    [Tags("Reporte Totales")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteTotales(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorExportacion.EjecutarAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
            request,
            TipoReporte.Totales,
            ReporteTotales,
            ReporteTotales,
            cancellationToken);
    }

    #endregion

    #region Endpoints - Reporte de Detalle de Pagos

    /// <summary>
    /// Obtiene los totales agregados del Reporte de Detalle de Pagos (cantidades y valores por tipo de cobro, impuestos, etc.).
    /// </summary>
    [HttpPost("detalle-pagos/totales")]
    [Tags("Reporte Detalle de Pagos")]
    [ProducesResponseType(typeof(RespuestaApi<ReporteDetallePagosTotalesDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarTotalesReporteDetallePagos(
        [FromBody] ReporteDetallePagosConsultaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var totales = await CasosDeUso.Ventas.ConsultarTotalesDetallePagos.EjecutarAsync(request, cancellationToken);
            return this.Ok(totales, "Totales obtenidos exitosamente");
        }
        catch (ArgumentException ex)
        {
            return this.BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Consulta el Reporte de Detalle de Pagos (datos/detalle) con filtros por fecha.
    /// Si se proporcionan pagina y tamanoPagina, la respuesta es paginada; si no, se retornan todos los datos.
    /// </summary>
    [HttpPost("detalle-pagos/consultar")]
    [Tags("Reporte Detalle de Pagos")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteDetallePagosItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteDetallePagosItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteDetallePagos(
        [FromBody] ReporteDetallePagosConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Ventas.ConsultarDetallePagos.EjecutarAsync(req, pag, tamPag, ct),
            "detalle pagos",
            ReporteDetallePagos,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Consulta el reporte Detalle de Pagos Grupales (agregado por producto/plan y fila TOTAL). Mismos filtros que el detalle de pagos salvo fechas: solo <c>FechaDesde</c> define el mes (cualquier día se normaliza al día 1 de ese mes); <c>FechaHasta</c> no se utiliza.
    /// </summary>
    [HttpPost("detalle-pagos/grupales/consultar")]
    [Tags("Reporte Detalle de Pagos")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteDetallePagosGrupalesItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteDetallePagosGrupalesItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteDetallePagosGrupales(
        [FromBody] ReporteDetallePagosConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Ventas.ConsultarDetallePagosGrupales.EjecutarAsync(req, pag, tamPag, ct),
            "detalle pagos grupales",
            ReporteDetallePagosGrupales,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Exporta el Reporte de Detalle de Pagos a Excel
    /// </summary>
    [HttpPost("detalle-pagos/exportar")]
    [Tags("Reporte Detalle de Pagos")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteDetallePagos(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorExportacion.EjecutarAsync<ReporteDetallePagosExportarRequest, ReporteDetallePagosItemDto>(
            request,
            TipoReporte.DetallePagos,
            ReporteDetallePagos,
            ReporteDetallePagos,
            cancellationToken);
    }

    /// <summary>
    /// Exporta el reporte Detalle de Pagos Grupales a Excel (mismos criterios de fecha que la consulta grupales: <c>FechaDesde</c> con normalización al día 1 del mes).
    /// </summary>
    [HttpPost("detalle-pagos/grupales/exportar")]
    [Tags("Reporte Detalle de Pagos")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteDetallePagosGrupales(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorExportacion.EjecutarAsync<ReporteDetallePagosExportarRequest, ReporteDetallePagosGrupalesItemDto>(
            request,
            TipoReporte.DetallePagosGrupales,
            ReporteDetallePagosGrupales,
            ReporteDetallePagosGrupales,
            cancellationToken);
    }

    #endregion

    #region Endpoints - Reporte de Cancelaciones

    /// <summary>
    /// Consulta el Reporte de Cancelaciones con los filtros especificados. Y parametros de paginación opcionales.
    /// </summary>
    [HttpPost("cancelaciones/consultar")]
    [Tags("Reporte Cancelaciones")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteCancelacionesItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteCancelacionesItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteCancelaciones(
        [FromBody] ReporteCancelacionesFiltrosRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Ventas.ConsultarCancelaciones.EjecutarAsync(req, pag, tamPag, ct),
            "cancelaciones",
            ReporteCancelaciones,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Exporta el Reporte de Cancelaciones a Excel
    /// </summary>
    [HttpPost("cancelaciones/exportar")]
    [Tags("Reporte Cancelaciones")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteCancelaciones(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorExportacion.EjecutarAsync<ReporteCancelacionesFiltrosRequest, ReporteCancelacionesItemDto>(
            request,
            TipoReporte.Cancelaciones,
            ReporteCancelaciones,
            ReporteCancelaciones,
            cancellationToken);
    }

    #endregion

    #region Endpoints - Reporte de Ventas y Desempeño

    /// <summary>
    /// Obtiene las opciones disponibles para los filtros del Reporte de Ventas y Desempeño
    /// </summary>
    [HttpGet("ventas-desempeno/filtros")]
    [ProducesResponseType(typeof(RespuestaApi<ReporteVentasDesempenoFiltrosDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<ReporteVentasDesempenoFiltrosDto>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerFiltrosVentasDesempeno(CancellationToken cancellationToken = default)
    {
        try
        {
            LoggerEventGrid.Info("Consulta de filtros de ventas y desempeño", new Dictionary<string, string>
            {
                { ClaveReporte, ReporteVentasDesempeno },
                { ClaveAccion, AccionObtenerFiltros }
            });

            var filtros = await CasosDeUso.Desempeno.ObtenerFiltros.EjecutarAsync(cancellationToken);

            return this.Ok(filtros, "Filtros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            LoggerEventGrid.Error("Error al obtener filtros de ventas y desempeno", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Consulta el Reporte de Ventas y Desempeño con los filtros especificados.
    /// Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada.
    /// Si NO se proporcionan, se retornan todos los datos sin paginación.
    /// </summary>
    [HttpPost("ventas-desempeno/consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteVentasDesempenoItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteVentasDesempenoItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteVentasDesempeno(
        [FromBody] ReporteVentasDesempenoConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.Desempeno.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "ventas y desempeno",
            ReporteVentasDesempeno,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Exporta el Reporte de Ventas y Desempeño a Excel
    /// </summary>
    [HttpPost("ventas-desempeno/exportar")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteVentasDesempeno(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorExportacion.EjecutarAsync<ReporteVentasDesempenoExportarRequest, ReporteVentasDesempenoItemDto>(
            request,
            TipoReporte.VentasDesempeno,
            "Ventas y Desempeño",
            ReporteVentasDesempeno,
            cancellationToken);
    }

    #endregion

    #region Endpoints - Reporte de Cuotas Cobradas

    /// <summary>
    /// Obtiene las opciones disponibles para los filtros del Reporte de Cuotas Cobradas
    /// </summary>
    [HttpGet("cuotas-cobradas/filtros")]
    [ProducesResponseType(typeof(RespuestaApi<ReporteCuotasCobradasFiltrosDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerFiltrosCuotasCobradas(
        CancellationToken cancellationToken = default)
    {
        try
        {
            LoggerEventGrid.Info("Consulta de filtros de cuotas cobradas", new Dictionary<string, string>
            {
                { ClaveReporte, ReporteCuotasCobradas },
                { ClaveAccion, AccionObtenerFiltros }
            });

            var filtros = await CasosDeUso.CuotasCobradas.ObtenerFiltros.EjecutarAsync(cancellationToken);

            return this.Ok(filtros, "Filtros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            LoggerEventGrid.Error("Error al obtener filtros de cuotas cobradas", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Consulta el Reporte de Cuotas Cobradas con los filtros especificados.
    /// Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada.
    /// Si NO se proporcionan, se retornan todos los datos sin paginación.
    /// </summary>
    [HttpPost("cuotas-cobradas/consultar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteCuotasCobradasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteCuotasCobradasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteCuotasCobradas(
        [FromBody] ReporteCuotasCobradasConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        return await EjecutorConsulta.EjecutarAsync(
            request,
            (req, pag, tamPag, ct) => CasosDeUso.CuotasCobradas.Consultar.EjecutarAsync(req, pag, tamPag, ct),
            "cuotas cobradas",
            ReporteCuotasCobradas,
            pagina,
            tamanoPagina,
            cancellationToken);
    }

    /// <summary>
    /// Exporta el Reporte de Cuotas Cobradas a Excel
    /// </summary>
    [HttpPost("cuotas-cobradas/exportar")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteCuotasCobradas(
        [FromBody] JsonElement body,
        CancellationToken cancellationToken = default)
    {
        ExportarReporteRequest? request = null;
        try
        {
            request = ConstruirExportarReporteRequest(body);

            var obtenerDatosSponsor = HttpContext.RequestServices.GetService(typeof(IObtenerDatosSponsorParaReporteServicio)) as IObtenerDatosSponsorParaReporteServicio;

            string? nombreSponsor = null;
            if (obtenerDatosSponsor != null)
            {
                var (nombre, _) = await obtenerDatosSponsor.ObtenerNombreYLogoAsync(request.SponsorId, cancellationToken);
                nombreSponsor = nombre;
            }

            request = request with { NombreArchivo = await RegistradorAuditoria.GenerarNombreArchivoAsync(nameof(TipoReporte.CuotasCobradas), nombreSponsor, cancellationToken: cancellationToken) };

            LogInicioExportacion(ReporteCuotasCobradas, request);

            var errorValidacion = ValidarRequestExportacion(request);
            if (errorValidacion != null) return errorValidacion;

            var (archivoBytes, cantidadRegistros) = await ExportService.ExportAsync<ReporteCuotasCobradasExportarRequest, ReporteCuotasCobradasItemDto>(
                TipoReporte.CuotasCobradas,
                request,
                cancellationToken);

            LogFinExportacion(ReporteCuotasCobradas, request.NombreArchivo, archivoBytes.Length);
            _ = RegistrarAuditoriaExportacionDesdeRequestAsync(CrearRequestAuditoriaExitoso(ReporteCuotasCobradas, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, archivoBytes.Length, cantidadRegistros), cancellationToken);

            var contenidoBase64 = Convert.ToBase64String(archivoBytes);
            var data = new ExportarReporteRespuestaDto(request.NombreArchivo, contenidoBase64);
            return this.Ok(RespuestaApi<ExportarReporteRespuestaDto>.Exito(data, "Exportación exitosa"));
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaExportacionDesdeRequestAsync(CrearRequestAuditoriaValidacionFallida(ReporteCuotasCobradas, null, ExtraerFiltrosParaAuditoria(request), request?.NombreArchivo ?? string.Empty, ex.Message), cancellationToken);
            LoggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaExportacionDesdeRequestAsync(CrearRequestAuditoriaError(ReporteCuotasCobradas, null, ExtraerFiltrosParaAuditoria(request), request?.NombreArchivo ?? string.Empty, ex.Message), cancellationToken);
            LoggerEventGrid.Error("Error al exportar reporte de cuotas cobradas", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Construye un ExportarReporteRequest desde el body JSON.
    /// Si los filtros vienen directamente en el body, los extrae y los coloca dentro de un objeto "filtros".
    /// </summary>
    private static ExportarReporteRequest ConstruirExportarReporteRequest(JsonElement body)
    {
        var perfiles = DeserializarPerfilesDesdeBody(body);
        if (body.TryGetProperty("filtros", out var filtrosElement) && filtrosElement.ValueKind == JsonValueKind.Object)
        {
            var campos = ExtraerCamposExportarRequest(body);
            return new ExportarReporteRequest(
                campos.TipoExportacion,
                campos.NombreReporte,
                campos.NombreArchivo,
                filtrosElement,
                campos.SponsorId,
                campos.ColumnMappings,
                perfiles);
        }

        var filtrosJsonElement = ConstruirFiltrosJsonElement(body);
        var campos2 = ExtraerCamposExportarRequest(body);

        return new ExportarReporteRequest(
            campos2.TipoExportacion,
            campos2.NombreReporte,
            campos2.NombreArchivo,
            filtrosJsonElement,
            campos2.SponsorId,
            campos2.ColumnMappings,
            perfiles);
    }

    /// <summary>
    /// Deserializa la propiedad raíz <c>perfiles</c> si existe (exportaciones de incentivos).
    /// </summary>
    private static IReadOnlyList<PerfilIncentivoExportacionEntrada>? DeserializarPerfilesDesdeBody(JsonElement body)
    {
        if (!body.TryGetProperty("perfiles", out var arr) || arr.ValueKind != JsonValueKind.Array)
            return null;

        try
        {
            var lista = JsonSerializer.Deserialize<List<PerfilIncentivoExportacionEntrada>>(arr.GetRawText(), JsonSerializerOptions);
            return lista;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static (ExportType TipoExportacion, string NombreReporte, string NombreArchivo, string? SponsorId, Dictionary<string, string>? ColumnMappings) ExtraerCamposExportarRequest(JsonElement body)
    {
        var tipoExportacion = body.TryGetProperty("tipoExportacion", out var tipoExp)
            ? JsonSerializer.Deserialize<ExportType>(tipoExp.GetRawText(), JsonSerializerOptions)
            : ExportType.Excel;

        var nombreReporte = body.TryGetProperty("nombreReporte", out var nomRep)
            ? nomRep.GetString() ?? string.Empty
            : string.Empty;

        var nombreArchivo = body.TryGetProperty("nombreArchivo", out var nomArch)
            ? nomArch.GetString() ?? string.Empty
            : string.Empty;

        var sponsorId = body.TryGetProperty("sponsorId", out var sponsor)
            ? sponsor.GetString()
            : null;
        if (string.IsNullOrEmpty(sponsorId) && body.TryGetProperty("idcompania", out var idCompania))
        {
            sponsorId = idCompania.GetString();
        }

        if (string.IsNullOrEmpty(sponsorId))
        {
            if (body.TryGetProperty("filtros", out var filtrosElement) && filtrosElement.ValueKind == JsonValueKind.Object)
            {
                sponsorId = ExtraerSponsorIdDesdeFiltros(filtrosElement);
            }

            if (string.IsNullOrEmpty(sponsorId))
            {
                sponsorId = ExtraerSponsorIdDesdeFiltros(body);
            }
        }

        Dictionary<string, string>? columnMappings = null;
        if (body.TryGetProperty("columnMappings", out var colMaps) && colMaps.ValueKind == JsonValueKind.Object)
        {
            columnMappings = JsonSerializer.Deserialize<Dictionary<string, string>>(colMaps.GetRawText());
        }

        return (tipoExportacion, nombreReporte, nombreArchivo, sponsorId, columnMappings);
    }

    /// <summary>
    /// Extrae el sponsorId desde los filtros. Busca en "sponsors" (lista), "Sponsors" (lista), "sponsorId" o "idcompania".
    /// </summary>
    private static string? ExtraerSponsorIdDesdeFiltros(JsonElement filtros)
    {
        if (filtros.TryGetProperty("sponsors", out var sponsors) && sponsors.ValueKind == JsonValueKind.Array && sponsors.GetArrayLength() > 0)
        {
            var primerSponsor = sponsors[0];
            if (primerSponsor.ValueKind == JsonValueKind.String)
            {
                return primerSponsor.GetString();
            }
        }

        if (filtros.TryGetProperty("Sponsors", out var sponsorsMayuscula) && sponsorsMayuscula.ValueKind == JsonValueKind.Array && sponsorsMayuscula.GetArrayLength() > 0)
        {
            var primerSponsor = sponsorsMayuscula[0];
            if (primerSponsor.ValueKind == JsonValueKind.String)
            {
                return primerSponsor.GetString();
            }
        }

        if (filtros.TryGetProperty("sponsorId", out var sponsorId) && sponsorId.ValueKind == JsonValueKind.String)
        {
            return sponsorId.GetString();
        }

        if (filtros.TryGetProperty("idcompania", out var idCompania) && idCompania.ValueKind == JsonValueKind.String)
        {
            return idCompania.GetString();
        }

        return null;
    }

    private static JsonElement ConstruirFiltrosJsonElement(JsonElement body)
    {
        var camposExportarRequest = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "tipoExportacion",
            "nombreReporte",
            "nombreArchivo",
            "sponsorId",
            "idcompania",
            "columnMappings"
        };

        byte[] jsonBytes;
        using (var stream = new System.IO.MemoryStream())
        {
            using (var writer = new Utf8JsonWriter(stream))
            {
                writer.WriteStartObject();
                foreach (var prop in body.EnumerateObject().Where(p => !camposExportarRequest.Contains(p.Name)))
                {
                    writer.WritePropertyName(prop.Name);
                    prop.Value.WriteTo(writer);
                }
                writer.WriteEndObject();
            }
            jsonBytes = stream.ToArray();
        }

        using var doc = JsonDocument.Parse(jsonBytes);
        return doc.RootElement.Clone();
    }

    #endregion

    #region Endpoints - Reporte de Digitalización

    /// <summary>
    /// Consulta el Reporte de Digitalización con los filtros especificados. Y parametros de paginación opcionales.
    /// </summary>
    [HttpPost("digitalizacion/consultar")]
    [Tags("Reporte Digitalización")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteDigitalizacionItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteDigitalizacionItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteDigitalizacion(
        [FromBody] ReporteDigitalizacionConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
            return new BadRequestObjectResult(MensajeRequestRequerido);

        // fechaHasta es obligatorio solo cuando no se busca por identificacionTitular
        var buscaSoloPorIdentificacion = !string.IsNullOrWhiteSpace(request.IdentificacionTitular);
        if (!buscaSoloPorIdentificacion && string.IsNullOrWhiteSpace(request.FechaHasta))
        {
            LoggerEventGrid.Warning(
                "Validación fallida en consulta de digitalización",
                new Dictionary<string, string> { { ClaveError, "fechaHasta es requerido" } });
            return new BadRequestObjectResult(RespuestaApi.Error(400, "fechaHasta es requerido cuando no se proporciona identificacionTitular.", (List<string>?)null));
        }

        try
        {
            return await EjecutorConsulta.EjecutarAsync(
                request,
                (req, pag, tamPag, ct) => CasosDeUso.Digitalizacion.Consultar.EjecutarAsync(req, pag, tamPag, ct),
                "digitalización",
                "Digitalización",
                pagina,
                tamanoPagina,
                cancellationToken);
        }
        catch (Exception ex)
        {
            LoggerEventGrid.Error(
                "Error al consultar reporte de digitalización",
                ex,
                new Dictionary<string, string> { { ClaveError, ex.Message } });
            return new ObjectResult(RespuestaApi.Error(500, MensajeErrorServidor, new List<string> { ex.Message })) { StatusCode = 500 };
        }
    }

    /// <summary>
    /// Exporta el Reporte de Digitalización a Excel
    /// </summary>
    [HttpPost("digitalizacion/exportar")]
    [Tags("Reporte Digitalización")]
    [ProducesResponseType(typeof(RespuestaApi<ExportarReporteRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteDigitalizacion(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
            return new BadRequestObjectResult(MensajeRequestRequerido);

        try
        {
            return await EjecutorExportacion.EjecutarAsync<ReporteDigitalizacionExportarRequest, ReporteDigitalizacionItemDto>(
                request,
                TipoReporte.Digitalizacion,
                "Digitalización",
                "Digitalización",
                cancellationToken);
        }
        catch (Exception ex)
        {
            LoggerEventGrid.Error(
                "Error al exportar reporte de digitalización",
                ex,
                new Dictionary<string, string> { { ClaveError, ex.Message } });
            return new ObjectResult(RespuestaApi.Error(500, MensajeErrorServidor, new List<string> { ex.Message })) { StatusCode = 500 };
        }
    }

    #endregion
}
