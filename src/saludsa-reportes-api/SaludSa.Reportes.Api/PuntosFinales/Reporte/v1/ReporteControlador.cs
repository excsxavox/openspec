using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Servicios;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Reporte.v1;

/// <summary>
/// Controlador para gestión de reportes de SaludSa
/// </summary>
[ApiController]
[ValidarPaginacion] // Valida automáticamente los parámetros de paginación en todos los endpoints
[Route("api/reportes/v1")]
[Produces("application/json")]
public class ReporteControlador : ControllerBase
{
    private const string ClaveError = "Error";
    private const string ClaveReporte = "Reporte";
    private const string ClaveAccion = "Accion";
    private const string ClaveFormato = "Formato";
    private const string ClaveNombreArchivo = "NombreArchivo";
    private const string ClaveTipoExportacion = "TipoExportacion";
    private const string ClaveTamanoBytes = "TamanoBytes";
    private const string MensajeErrorValidacionConsulta = "Error de validación en consulta: {Mensaje}";
    private const string MensajeErrorValidacion = "Error de validación";
    private const string MensajeErrorServidor = "Error al procesar la solicitud";
    private const string MensajeErrorValidacionExportacion = "Error de validación en exportación: {Mensaje}";
    private const string MensajeErrorValidacionExportacionTexto = "Error de validación en exportación";
    private const string MensajeTipoExportacionNoSoportado = "Solo se soporta exportación a Excel por el momento";
    private const string MensajeTipoExportacionNoSoportadoLog = "Tipo de exportación no soportado";
    private const string MensajeNombreArchivoRequerido = "El nombre del archivo es requerido";
    private const string ExtensionXlsx = ".xlsx";
    private const string MensajeNombreArchivoDebeTenerExtension = "El nombre del archivo debe tener extensión .xlsx";
    private const string AccionExportar = "Exportar";
    private const string ContentTypeExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    
    // Constantes de nombres de reportes para evitar literales duplicados
    private const string ReporteVentas = "Ventas";
    private const string ReporteTotales = "Totales";
    private const string ReporteCancelaciones = "Cancelaciones";
    private const string ReporteVentasDesempeno = "VentasDesempeno";
    private const string ReporteCuotasCobradas = "CuotasCobradas";
    private const string ReporteAlertas = "Alertas";
    private const string ReporteMovimientoAgencias = "MovimientoAgencias";
    private const string ReporteSiniestros = "Siniestros";
    private const string ClaveTipoReporte = "TipoReporte";
    
    // Constantes de resultados de operación
    private const string ResultadoExitoso = "Exitoso";
    private const string ResultadoError = "Error";
    private const string ResultadoValidacionFallida = "ValidacionFallida";
    
    // Constantes para logs de acciones
    private const string AccionObtenerFiltros = "ObtenerFiltros";

    /// <summary>Parámetros para registrar auditoría de exportación (S107: agrupa parámetros).</summary>
    private sealed record RegistrarAuditoriaExportacionRequest(
        string TipoReporte,
        string? Subreporte,
        object? Filtros,
        string? NombreArchivo,
        long? TamanoArchivoBytes,
        int? CantidadRegistros,
        string ResultadoOperacion,
        string? MensajeDetalle = null);
    
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
        AllowTrailingCommas = true,
        ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip
    };
    
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly ReporteCasosDeUsoAgrupados _casosDeUso;
    private readonly ExportService _exportService;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly IObtenerNombrePerfilPorUsuario? _obtenerNombrePerfil;
    private readonly string _servicioOrigen;

    /// <summary>
    /// Inicializa el controlador con logger, auditoría, casos de uso, servicio de exportación y configuración.
    /// </summary>
    public ReporteControlador(
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        ReporteCasosDeUsoAgrupados casosDeUso,
        ExportService exportService,
        IConfiguration configuration,
        IHttpContextAccessor? httpContextAccessor = null,
        IObtenerNombrePerfilPorUsuario? obtenerNombrePerfil = null)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _casosDeUso = casosDeUso ?? throw new ArgumentNullException(nameof(casosDeUso));
        _exportService = exportService ?? throw new ArgumentNullException(nameof(exportService));
        _httpContextAccessor = httpContextAccessor;
        _obtenerNombrePerfil = obtenerNombrePerfil;
        _servicioOrigen = configuration["Auditoria:ServicioOrigen"] ?? "SaludSa.Reportes.Api";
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
        try
        {
            var respuestaRepositorio = await _casosDeUso.Ventas.ConsultarVentas.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            var resultado = this.RespuestaDesdeRepositorio(respuestaRepositorio);
            
            // Registrar auditoría exitosa
            if (resultado is OkObjectResult)
            {
                var totalRegistros = ExtraerTotalRegistros(resultado);
                _ = RegistrarAuditoriaConsultaAsync(ReporteVentas, null, request, totalRegistros, ResultadoExitoso, null, cancellationToken);
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteVentas, null, request, null, ResultadoValidacionFallida, ex.Message, cancellationToken);
            _loggerEventGrid.Warning("Validacion fallida en consulta de ventas", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteVentas, null, request, null, ResultadoError, ex.Message, cancellationToken);
            _loggerEventGrid.Error("Error al consultar ventas", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Exporta el Reporte de Ventas a Excel
    /// </summary>
    [HttpPost("ventas/exportar")]
    [Tags("Reporte Ventas")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteVentas(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
                request = request with { NombreArchivo = GenerarNombreArchivoReporte(nameof(TipoReporte.Ventas)) };
            LogInicioExportacion(ReporteVentas, request);

            var errorValidacion = ValidarRequestExportacion(request);
            if (errorValidacion != null) return errorValidacion;

            var (archivoBytes, cantidadRegistros) = await _exportService.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(
                TipoReporte.Ventas,
                request,
                cancellationToken);

            LogFinExportacion(ReporteVentas, request.NombreArchivo, archivoBytes.Length);
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteVentas, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, archivoBytes.Length, cantidadRegistros, ResultadoExitoso), cancellationToken);

            return File(archivoBytes, ContentTypeExcel, request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            return ManejarExcepcionValidacionExportacion(ex, ReporteVentas, request);
        }
        catch (Exception ex)
        {
            return ManejarExcepcionExportacion(ex, ReporteVentas, ReporteVentas, request);
        }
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
        try
        {
            if ((pagina.HasValue && !tamanoPagina.HasValue) || (!pagina.HasValue && tamanoPagina.HasValue))
            {
                return this.BadRequest("Si se proporciona paginación, ambos parámetros 'pagina' y 'tamanoPagina' son requeridos");
            }

            var respuesta = await _casosDeUso.Ventas.ConsultarTotales.EjecutarAsync(
                request,
                pagina ?? 1,
                tamanoPagina ?? int.MaxValue,
                cancellationToken);

            // Convertir ReporteTotalConsultaResponse a RespuestaConsultaRepositorio
            var respuestaRepositorio = new RespuestaConsultaRepositorio<ReporteTotalItemDto>(
                datos: respuesta.Datos,
                totalRegistros: respuesta.Paginado.TotalRegistros,
                pagina: pagina,
                tamanoPagina: tamanoPagina);

            var resultado = this.RespuestaDesdeRepositorio(respuestaRepositorio);
            
            // Registrar auditoría exitosa
            if (resultado is OkObjectResult)
            {
                var totalRegistros = ExtraerTotalRegistros(resultado);
                _ = RegistrarAuditoriaConsultaAsync(ReporteTotales, null, request, totalRegistros, ResultadoExitoso, null, cancellationToken);
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteTotales, null, request, null, ResultadoValidacionFallida, ex.Message, cancellationToken);
            _loggerEventGrid.Warning("Validacion fallida en consulta de totales", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteTotales, null, request, null, ResultadoError, ex.Message, cancellationToken);
            _loggerEventGrid.Error("Error al consultar totales", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Exporta el Reporte Total a Excel
    /// </summary>
    [HttpPost("totales/exportar")]
    [Tags("Reporte Totales")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteTotales(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
                request = request with { NombreArchivo = GenerarNombreArchivoReporte(nameof(TipoReporte.Totales)) };
            LogInicioExportacion(ReporteTotales, request);

            var errorValidacion = ValidarRequestExportacion(request);
            if (errorValidacion != null) return errorValidacion;

            var (archivoBytes, cantidadRegistros) = await _exportService.ExportAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
                TipoReporte.Totales,
                request,
                cancellationToken);

            LogFinExportacion(ReporteTotales, request.NombreArchivo, archivoBytes.Length);
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteTotales, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, archivoBytes.Length, cantidadRegistros, ResultadoExitoso), cancellationToken);

            return File(archivoBytes, ContentTypeExcel, request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            return ManejarExcepcionValidacionExportacion(ex, ReporteTotales, request);
        }
        catch (Exception ex)
        {
            return ManejarExcepcionExportacion(ex, ReporteTotales, ReporteTotales, request);
        }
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
        [FromBody] ReporteCancelacionesConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuestaRepositorio = await _casosDeUso.Ventas.ConsultarCancelaciones.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            var resultado = this.RespuestaDesdeRepositorio(respuestaRepositorio);
            
            // Registrar auditoría exitosa
            if (resultado is OkObjectResult)
            {
                var totalRegistros = ExtraerTotalRegistros(resultado);
                _ = RegistrarAuditoriaConsultaAsync(ReporteCancelaciones, null, request, totalRegistros, ResultadoExitoso, null, cancellationToken);
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteCancelaciones, null, request, null, ResultadoValidacionFallida, ex.Message, cancellationToken);
            _loggerEventGrid.Warning("Validacion fallida en consulta de cancelaciones", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteCancelaciones, null, request, null, ResultadoError, ex.Message, cancellationToken);
            _loggerEventGrid.Error("Error al consultar cancelaciones", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Exporta el Reporte de Cancelaciones a Excel
    /// </summary>
    [HttpPost("cancelaciones/exportar")]
    [Tags("Reporte Cancelaciones")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteCancelaciones(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
                request = request with { NombreArchivo = GenerarNombreArchivoReporte(nameof(TipoReporte.Cancelaciones)) };
            LogInicioExportacion(ReporteCancelaciones, request);

            var errorValidacion = ValidarRequestExportacion(request);
            if (errorValidacion != null) return errorValidacion;

            var (archivoBytes, cantidadRegistros) = await _exportService.ExportAsync<ReporteCancelacionesExportarRequest, ReporteCancelacionesItemDto>(
                TipoReporte.Cancelaciones,
                request,
                cancellationToken);

            LogFinExportacion(ReporteCancelaciones, request.NombreArchivo, archivoBytes.Length);
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteCancelaciones, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, archivoBytes.Length, cantidadRegistros, ResultadoExitoso), cancellationToken);

            return File(archivoBytes, ContentTypeExcel, request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            return ManejarExcepcionValidacionExportacion(ex, ReporteCancelaciones, request);
        }
        catch (Exception ex)
        {
            return ManejarExcepcionExportacion(ex, ReporteCancelaciones, ReporteCancelaciones, request);
        }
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
            _loggerEventGrid.Info("Consulta de filtros de ventas y desempeño", new Dictionary<string, string>
            {
                { ClaveReporte, ReporteVentasDesempeno },
                { ClaveAccion, AccionObtenerFiltros }
            });

            var filtros = await _casosDeUso.Desempeno.ObtenerFiltros.EjecutarAsync(cancellationToken);

            return this.Ok(filtros, "Filtros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener filtros de ventas y desempeno", ex, new Dictionary<string, string>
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
        try
        {
            var respuestaRepositorio = await _casosDeUso.Desempeno.Consultar.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            var resultado = this.RespuestaDesdeRepositorio(respuestaRepositorio);
            
            // Registrar auditoría exitosa
            if (resultado is OkObjectResult)
            {
                var totalRegistros = ExtraerTotalRegistros(resultado);
                _ = RegistrarAuditoriaConsultaAsync(ReporteVentasDesempeno, null, request, totalRegistros, ResultadoExitoso, null, cancellationToken);
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteVentasDesempeno, null, request, null, ResultadoValidacionFallida, ex.Message, cancellationToken);
            _loggerEventGrid.Warning("Validacion fallida en consulta de ventas y desempeno", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteVentasDesempeno, null, request, null, ResultadoError, ex.Message, cancellationToken);
            _loggerEventGrid.Error("Error al consultar ventas y desempeno", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Exporta el Reporte de Ventas y Desempeño a Excel
    /// </summary>
    [HttpPost("ventas-desempeno/exportar")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteVentasDesempeno(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
                request = request with { NombreArchivo = GenerarNombreArchivoReporte(nameof(TipoReporte.VentasDesempeno)) };
            LogInicioExportacion(ReporteVentasDesempeno, request);

            var errorValidacion = ValidarRequestExportacion(request);
            if (errorValidacion != null) return errorValidacion;

            var (archivoBytes, cantidadRegistros) = await _exportService.ExportAsync<ReporteVentasDesempenoExportarRequest, ReporteVentasDesempenoItemDto>(
                TipoReporte.VentasDesempeno,
                request,
                cancellationToken);

            LogFinExportacion(ReporteVentasDesempeno, request.NombreArchivo, archivoBytes.Length);
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteVentasDesempeno, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, archivoBytes.Length, cantidadRegistros, ResultadoExitoso), cancellationToken);

            return File(archivoBytes, ContentTypeExcel, request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            return ManejarExcepcionValidacionExportacion(ex, ReporteVentasDesempeno, request);
        }
        catch (Exception ex)
        {
            return ManejarExcepcionExportacion(ex, ReporteVentasDesempeno, "Ventas y Desempeño", request);
        }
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
            _loggerEventGrid.Info("Consulta de filtros de cuotas cobradas", new Dictionary<string, string>
            {
                { ClaveReporte, ReporteCuotasCobradas },
                { ClaveAccion, AccionObtenerFiltros }
            });

            var filtros = await _casosDeUso.CuotasCobradas.ObtenerFiltros.EjecutarAsync(cancellationToken);

            return this.Ok(filtros, "Filtros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener filtros de cuotas cobradas", ex, new Dictionary<string, string>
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
        try
        {
            var respuestaRepositorio = await _casosDeUso.CuotasCobradas.Consultar.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            var resultado = this.RespuestaDesdeRepositorio(respuestaRepositorio);
            
            // Registrar auditoría exitosa
            if (resultado is OkObjectResult)
            {
                var totalRegistros = ExtraerTotalRegistros(resultado);
                _ = RegistrarAuditoriaConsultaAsync(ReporteCuotasCobradas, null, request, totalRegistros, ResultadoExitoso, null, cancellationToken);
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteCuotasCobradas, null, request, null, ResultadoValidacionFallida, ex.Message, cancellationToken);
            _loggerEventGrid.Warning("Validacion fallida en consulta de cuotas cobradas", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteCuotasCobradas, null, request, null, ResultadoError, ex.Message, cancellationToken);
            _loggerEventGrid.Error("Error al consultar cuotas cobradas", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Exporta el Reporte de Cuotas Cobradas a Excel
    /// </summary>
    [HttpPost("cuotas-cobradas/exportar")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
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
            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
                request = request with { NombreArchivo = GenerarNombreArchivoReporte(nameof(TipoReporte.CuotasCobradas)) };

            LogInicioExportacion(ReporteCuotasCobradas, request);

            var errorValidacion = ValidarRequestExportacion(request);
            if (errorValidacion != null) return errorValidacion;

            var (archivoBytes, cantidadRegistros) = await _exportService.ExportAsync<ReporteCuotasCobradasExportarRequest, ReporteCuotasCobradasItemDto>(
                TipoReporte.CuotasCobradas,
                request,
                cancellationToken);

            LogFinExportacion(ReporteCuotasCobradas, request.NombreArchivo, archivoBytes.Length);
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteCuotasCobradas, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, archivoBytes.Length, cantidadRegistros, ResultadoExitoso), cancellationToken);

            return File(archivoBytes, ContentTypeExcel, request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteCuotasCobradas, null, ExtraerFiltrosParaAuditoria(request), request?.NombreArchivo ?? string.Empty, null, null, ResultadoValidacionFallida, ex.Message), cancellationToken);
            _loggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteCuotasCobradas, null, ExtraerFiltrosParaAuditoria(request), request?.NombreArchivo ?? string.Empty, null, null, ResultadoError, ex.Message), cancellationToken);
            _loggerEventGrid.Error("Error al exportar reporte de cuotas cobradas", ex, new Dictionary<string, string>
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
    private ExportarReporteRequest ConstruirExportarReporteRequest(JsonElement body)
    {
        // Si ya existe un objeto "filtros", usarlo directamente
        if (body.TryGetProperty("filtros", out var filtrosElement) && filtrosElement.ValueKind == JsonValueKind.Object)
        {
            var campos = ExtraerCamposExportarRequest(body);
            return new ExportarReporteRequest(
                campos.TipoExportacion,
                campos.NombreReporte,
                campos.NombreArchivo,
                filtrosElement,
                campos.SponsorId,
                campos.ColumnMappings
            );
        }

        // Si no existe "filtros", construir el objeto filtros con todos los campos que no son parte de ExportarReporteRequest
        var filtrosJsonElement = ConstruirFiltrosJsonElement(body);
        var campos2 = ExtraerCamposExportarRequest(body);

        return new ExportarReporteRequest(
            campos2.TipoExportacion,
            campos2.NombreReporte,
            campos2.NombreArchivo,
            filtrosJsonElement,
            campos2.SponsorId,
            campos2.ColumnMappings
        );
    }

    private (ExportType TipoExportacion, string NombreReporte, string NombreArchivo, string? SponsorId, Dictionary<string, string>? ColumnMappings) ExtraerCamposExportarRequest(JsonElement body)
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
        
        // SponsorId puede venir como "sponsorId" o como "idcompania" en el body
        var sponsorId = body.TryGetProperty("sponsorId", out var sponsor)
            ? sponsor.GetString()
            : null;
        if (string.IsNullOrEmpty(sponsorId) && body.TryGetProperty("idcompania", out var idCompania))
        {
            sponsorId = idCompania.GetString();
        }
        
        // Si no viene en el body, intentar obtenerlo desde los filtros (igual que en consulta)
        // Los filtros pueden tener "Sponsors" como lista, tomar el primer elemento
        if (string.IsNullOrEmpty(sponsorId))
        {
            // Buscar en el objeto "filtros" si existe
            if (body.TryGetProperty("filtros", out var filtrosElement) && filtrosElement.ValueKind == JsonValueKind.Object)
            {
                sponsorId = ExtraerSponsorIdDesdeFiltros(filtrosElement);
            }
            
            // Si no está en "filtros", buscar directamente en el body (cuando los filtros están en el nivel raíz)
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
        // Buscar "sponsors" o "Sponsors" como lista (tomar el primer elemento)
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
        
        // Buscar "sponsorId" o "idcompania" como string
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
            _loggerEventGrid.Info("Consulta de filtros de alertas", new Dictionary<string, string>
            {
                { ClaveReporte, ReporteAlertas },
                { ClaveAccion, AccionObtenerFiltros }
            });

            var filtros = await _casosDeUso.Alertas.ObtenerFiltros.EjecutarAsync(cancellationToken);

            return this.Ok(filtros, "Filtros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener filtros de alertas", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Endpoint UNIFICADO para consultar cualquier tipo de Reporte de Alertas.
    /// Este es el ÚNICO endpoint que debe usarse para consultar reportes de alertas.
    /// 
    /// El tipo de reporte se especifica mediante el campo OBLIGATORIO "tipoReporte" en el body usando los códigos del catálogo:
    /// - "REVENTAS" - Reporte de Re-ventas
    /// - "CANCELACIONES_CUOTA_01" - Reporte de Cancelaciones Cuota 0 y 1
    /// - "CANCELACIONES_VENDEDOR" - Reporte de Cancelaciones por Vendedor
    /// - "DEVOLUCIONES" - Reporte de Devoluciones
    /// 
    /// También acepta nombres descriptivos: "Re-ventas", "Cancelaciones Cuota 0 y 1", "Cancelaciones por Vendedor", "Devoluciones"
    /// 
    /// Filtros disponibles según el tipo de reporte:
    /// - Todos: fechaDesde, fechaHasta, sponsors, gruposProducto, productos, planes
    /// - Cancelaciones por Vendedor: adicionalmente acepta "vendedores"
    /// - Todos aceptan filtros dinámicos de zonificación: zona, sucursal, agencia, region, provincia, ciudad
    /// 
    /// Paginación:
    /// - Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada.
    /// - Si NO se proporcionan, se retornan todos los datos sin paginación.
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
                _ = RegistrarAuditoriaConsultaAsync(ReporteAlertas, null, null, null, ResultadoValidacionFallida, "El request es requerido", cancellationToken);
                return this.BadRequest("El request es requerido");
            }

            if (!ModelState.IsValid)
            {
                var mensajeModelState = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                if (string.IsNullOrWhiteSpace(mensajeModelState)) mensajeModelState = "Error de validación";
                _ = RegistrarAuditoriaConsultaAsync(ReporteAlertas, request.TipoReporte.ToString(), request, null, ResultadoValidacionFallida, mensajeModelState, cancellationToken);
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
                _ = RegistrarAuditoriaConsultaAsync(ReporteAlertas, request.TipoReporte.ToString(), request, null, ResultadoValidacionFallida, $"Tipo de reporte '{request.TipoReporte}' no es válido", cancellationToken);
                return this.BadRequest($"Tipo de reporte '{request.TipoReporte}' no es válido");
            }

            // Registrar auditoría exitosa si el resultado es OK
            if (resultado is OkObjectResult)
            {
                var totalRegistros = ExtraerTotalRegistros(resultado);
                _ = RegistrarAuditoriaConsultaAsync(ReporteAlertas, request.TipoReporte.ToString(), request, totalRegistros, ResultadoExitoso, null, cancellationToken);
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteAlertas, request?.TipoReporte.ToString(), request, null, ResultadoValidacionFallida, ex.Message, cancellationToken);
            _loggerEventGrid.Warning("Validacion fallida en consulta unificada de alertas", new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { ClaveTipoReporte, request?.TipoReporte.ToString() ?? "null" }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteAlertas, request?.TipoReporte.ToString(), request, null, ResultadoError, ex.Message, cancellationToken);
            _loggerEventGrid.Error("Error al consultar reporte de alertas unificado", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { ClaveTipoReporte, request?.TipoReporte.ToString() ?? "null" }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Exporta cualquier tipo de Reporte de Alertas a Excel.
    /// El tipo de reporte se especifica mediante el campo tipoReporte en el body usando los códigos del catálogo.
    /// Códigos válidos: "REVENTAS", "CANCELACIONES_CUOTA_01", "CANCELACIONES_VENDEDOR", "DEVOLUCIONES"
    /// También acepta nombres: "Re-ventas", "Cancelaciones Cuota 0 y 1", "Cancelaciones por Vendedor", "Devoluciones"
    /// </summary>
    [HttpPost("alertas/exportar")]
    [Tags("Reporte Alertas")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteAlertasUnificado(
        [FromBody] ExportarReporteAlertasUnificadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
                request = request with { NombreArchivo = GenerarNombreArchivoReporte("Alertas" + request.TipoReporte.ToString()) };
            _loggerEventGrid.Info("Exportación de reporte de alertas unificado iniciada", new Dictionary<string, string>
            {
                { ClaveReporte, request.TipoReporte.ToString() },
                { ClaveAccion, AccionExportar },
                { ClaveFormato, request.TipoExportacion.ToString() },
                { ClaveNombreArchivo, request.NombreArchivo }
            });

            if (request.TipoExportacion != ExportType.Excel)
            {
                _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, null, null, ResultadoValidacionFallida, "Tipo de exportación no soportado"), cancellationToken);
                return this.BadRequest(MensajeTipoExportacionNoSoportado);
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, null, null, null, ResultadoValidacionFallida, "Nombre de archivo requerido"), cancellationToken);
                return this.BadRequest(MensajeNombreArchivoRequerido);
            }

            if (!request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
            {
                _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, null, null, ResultadoValidacionFallida, "Extensión de archivo inválida"), cancellationToken);
                return this.BadRequest(MensajeNombreArchivoDebeTenerExtension);
            }

            var (resultado, cantidadRegistros) = await (request.TipoReporte switch
            {
                TipoReporteAlertas.Reventas => ExportarReventasUnificado(request, cancellationToken),
                TipoReporteAlertas.CancelacionesCuota01 => ExportarCancelacionesCuota01Unificado(request, cancellationToken),
                TipoReporteAlertas.CancelacionesVendedor => ExportarCancelacionesVendedorUnificado(request, cancellationToken),
                TipoReporteAlertas.Devoluciones => ExportarDevolucionesUnificado(request, cancellationToken),
                _ => Task.FromResult<(IActionResult, int)>((this.BadRequest($"Tipo de reporte '{request.TipoReporte}' no es válido"), 0))
            });

            // Registrar auditoría exitosa si el resultado es FileResult
            if (resultado is FileContentResult fileResult)
            {
                _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, fileResult.FileContents.Length, cantidadRegistros, ResultadoExitoso), cancellationToken);
            }
            else if (resultado is BadRequestObjectResult)
            {
                _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, null, null, ResultadoValidacionFallida, "Tipo de reporte no válido"), cancellationToken);
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, null, null, ResultadoValidacionFallida, ex.Message), cancellationToken);
            _loggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { ClaveTipoReporte, request.TipoReporte.ToString() }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteAlertas, request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, null, null, ResultadoError, ex.Message), cancellationToken);
            _loggerEventGrid.Error("Error al exportar reporte de alertas unificado", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { ClaveTipoReporte, request.TipoReporte.ToString() }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }


    #region Métodos auxiliares para endpoints unificados

    private async Task<IActionResult> ConsultarReventasUnificado(
        ReporteAlertasConsultaUnificadoRequest request,
        int? pagina,
        int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        var requestEspecifico = CrearRequestReventas(request);
        var respuestaRepositorio = await _casosDeUso.Alertas.ConsultarReventas.EjecutarAsync(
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
        var respuestaRepositorio = await _casosDeUso.Alertas.ConsultarCancelacionesCuota01.EjecutarAsync(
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
        var respuestaRepositorio = await _casosDeUso.Alertas.ConsultarCancelacionesVendedor.EjecutarAsync(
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
        var respuestaRepositorio = await _casosDeUso.Alertas.ConsultarDevoluciones.EjecutarAsync(
            requestEspecifico,
            pagina,
            tamanoPagina,
            cancellationToken);
        return this.RespuestaDesdeRepositorio(respuestaRepositorio);
    }

    /// <summary>
    /// Mapea TipoReporteAlertas a TipoReporte para uso en servicios internos (exportación)
    /// </summary>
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

    private async Task<(IActionResult Result, int CantidadRegistros)> ExportarReventasUnificado(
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

    private async Task<(IActionResult Result, int CantidadRegistros)> ExportarCancelacionesCuota01Unificado(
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

    private async Task<(IActionResult Result, int CantidadRegistros)> ExportarCancelacionesVendedorUnificado(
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

    private async Task<(IActionResult Result, int CantidadRegistros)> ExportarDevolucionesUnificado(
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

    private async Task<(IActionResult Result, int CantidadRegistros)> ExportarReporteGenerico(
        object filtrosEspecificos,
        TipoReporte tipoReporte,
        ExportarReporteAlertasUnificadoRequest request,
        CancellationToken cancellationToken)
    {
        var exportRequest = new ExportarReporteRequest(
            request.TipoExportacion,
            request.NombreReporte,
            request.NombreArchivo,
            JsonSerializer.SerializeToElement(filtrosEspecificos),
            request.SponsorId,
            request.ColumnMappings);

        var (archivoBytes, cantidadRegistros) = tipoReporte switch
        {
            TipoReporte.AlertasReventas => await _exportService.ExportAsync<ReporteAlertasReventasExportarRequest, ReporteAlertasReventasItemDto>(
                tipoReporte, exportRequest, cancellationToken),
            TipoReporte.AlertasCancelacionesCuota01 => await _exportService.ExportAsync<ReporteAlertasCancelacionesCuota01ExportarRequest, ReporteAlertasCancelacionesCuota01ItemDto>(
                tipoReporte, exportRequest, cancellationToken),
            TipoReporte.AlertasCancelacionesVendedor => await _exportService.ExportAsync<ReporteAlertasCancelacionesVendedorExportarRequest, ReporteAlertasCancelacionesVendedorItemDto>(
                tipoReporte, exportRequest, cancellationToken),
            TipoReporte.AlertasDevoluciones => await _exportService.ExportAsync<ReporteAlertasDevolucionesExportarRequest, ReporteAlertasDevolucionesItemDto>(
                tipoReporte, exportRequest, cancellationToken),
            _ => throw new NotSupportedException($"Tipo de reporte '{tipoReporte}' no soportado para exportación")
        };

        return (File(archivoBytes, ContentTypeExcel, request.NombreArchivo), cantidadRegistros);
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

    #region Métodos helper para exportación

    /// <summary>
    /// Extrae los filtros del request de exportación para auditoría
    /// </summary>
    private static object? ExtraerFiltrosParaAuditoria(ExportarReporteRequest? request)
    {
        if (request == null)
            return null;
            
        return request.Filtros.ValueKind != JsonValueKind.Null && 
               request.Filtros.ValueKind != JsonValueKind.Undefined 
            ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) 
            : null;
    }

    /// <summary>
    /// Valida las condiciones comunes de un request de exportación
    /// </summary>
    /// <returns>BadRequestObjectResult con el error si la validación falla, null si es válido</returns>
    private BadRequestObjectResult? ValidarRequestExportacion(ExportarReporteRequest request)
    {
        if (request.TipoExportacion != ExportType.Excel)
        {
            _loggerEventGrid.Warning(MensajeTipoExportacionNoSoportadoLog, new Dictionary<string, string>
            {
                { ClaveTipoExportacion, request.TipoExportacion.ToString() }
            });
            return this.BadRequest(MensajeTipoExportacionNoSoportado);
        }

        if (string.IsNullOrWhiteSpace(request.NombreArchivo))
        {
            return this.BadRequest(MensajeNombreArchivoRequerido);
        }

        if (!request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
        {
            return this.BadRequest(MensajeNombreArchivoDebeTenerExtension);
        }

        return null;
    }

    /// <summary>
    /// Registra el inicio de una exportación en el log
    /// </summary>
    private void LogInicioExportacion(string nombreReporte, ExportarReporteRequest request)
    {
        _loggerEventGrid.Info($"Exportación de reporte de {nombreReporte} iniciada", new Dictionary<string, string>
        {
            { ClaveReporte, nombreReporte },
            { ClaveAccion, AccionExportar },
            { ClaveFormato, request.TipoExportacion.ToString() },
            { ClaveNombreArchivo, request.NombreArchivo }
        });
    }

    /// <summary>
    /// Registra la finalización de una exportación en el log
    /// </summary>
    private void LogFinExportacion(string nombreReporte, string nombreArchivo, int tamanoBytes)
    {
        _loggerEventGrid.Info($"Exportación de reporte de {nombreReporte} completada", new Dictionary<string, string>
        {
            { ClaveReporte, nombreReporte },
            { ClaveNombreArchivo, nombreArchivo },
            { ClaveTamanoBytes, tamanoBytes.ToString() }
        });
    }

    /// <summary>
    /// Maneja una excepción de validación (ArgumentException) en exportación
    /// </summary>
    private IActionResult ManejarExcepcionValidacionExportacion(
        ArgumentException ex, 
        string tipoReporte, 
        ExportarReporteRequest request)
    {
        _ = RegistrarAuditoriaExportacionAsync(
            new RegistrarAuditoriaExportacionRequest(tipoReporte, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, null, null, ResultadoValidacionFallida, ex.Message),
            CancellationToken.None);
            
        _loggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
        {
            { ClaveError, ex.Message }
        });
        return this.BadRequest(ex.Message);
    }

    /// <summary>
    /// Maneja una excepción general en exportación
    /// </summary>
    private IActionResult ManejarExcepcionExportacion(
        Exception ex, 
        string tipoReporte, 
        string nombreReporteDescriptivo,
        ExportarReporteRequest request)
    {
        _ = RegistrarAuditoriaExportacionAsync(
            new RegistrarAuditoriaExportacionRequest(tipoReporte, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, null, null, ResultadoError, ex.Message),
            CancellationToken.None);
            
        _loggerEventGrid.Error($"Error al exportar reporte de {nombreReporteDescriptivo}", ex, new Dictionary<string, string>
        {
            { ClaveError, ex.Message }
        });
        return this.InternalServerError(MensajeErrorServidor);
    }

    #endregion

    #region Métodos helper para auditoría

    /// <summary>
    /// Extrae el total de registros de una respuesta API de manera dinámica usando reflexión
    /// </summary>
    private static int? ExtraerTotalRegistros(IActionResult resultado)
    {
        if (resultado is not OkObjectResult okResult || okResult.Value == null)
            return null;

        var valor = okResult.Value;
        var tipoValor = valor.GetType();

        // Verificar si es RespuestaApi<T>
        if (!tipoValor.IsGenericType || tipoValor.GetGenericTypeDefinition() != typeof(RespuestaApi<>))
            return null;

        var propiedadData = tipoValor.GetProperty("Data");
        if (propiedadData == null)
            return null;

        var data = propiedadData.GetValue(valor);
        if (data == null)
            return null;

        var tipoData = data.GetType();

        // Si es DatosPaginados<T>, extraer TotalRegistros desde Paginado
        if (tipoData.IsGenericType && tipoData.GetGenericTypeDefinition() == typeof(DatosPaginados<>))
        {
            return ExtraerTotalRegistrosDesdeDatosPaginados(data);
        }

        // Si es List<T>, retornar Count
        if (tipoData.IsGenericType && tipoData.GetGenericTypeDefinition() == typeof(List<>))
        {
            return ExtraerCountDesdeLista(data);
        }

        return null;
    }

    /// <summary>
    /// Extrae el total de registros desde DatosPaginados usando reflexión
    /// </summary>
    private static int? ExtraerTotalRegistrosDesdeDatosPaginados(object datosPaginados)
    {
        var propiedadPaginado = datosPaginados.GetType().GetProperty("Paginado");
        if (propiedadPaginado == null)
            return null;

        var paginado = propiedadPaginado.GetValue(datosPaginados);
        if (paginado == null)
            return null;

        var propiedadTotalRegistros = paginado.GetType().GetProperty("TotalRegistros");
        if (propiedadTotalRegistros == null)
            return null;

        var totalRegistros = propiedadTotalRegistros.GetValue(paginado);
        return totalRegistros is int total ? total : null;
    }

    /// <summary>
    /// Extrae el count desde una List usando reflexión
    /// </summary>
    private static int? ExtraerCountDesdeLista(object lista)
    {
        var propiedadCount = lista.GetType().GetProperty("Count");
        if (propiedadCount == null)
            return null;

        var count = propiedadCount.GetValue(lista);
        return count is int total ? total : null;
    }

    /// <summary>
    /// Registra un evento de auditoría para consulta de reporte (incluye perfil del usuario vía gRPC Perfil).
    /// </summary>
    private async Task RegistrarAuditoriaConsultaAsync(
        string tipoReporte,
        string? subreporte,
        object? filtros,
        int? cantidadRegistros,
        string resultadoOperacion,
        string? mensajeDetalle = null,
        CancellationToken cancellationToken = default)
    {
        if (_auditoria == null)
            return;

        try
        {
            var evento = new ReporteEvento
            {
                TipoReporte = tipoReporte,
                Subreporte = subreporte,
                Accion = "Consultar",
                FiltrosAplicados = filtros != null ? JsonSerializer.Serialize(filtros, JsonSerializerOptions) : null,
                CantidadRegistros = cantidadRegistros,
                ResultadoOperacion = resultadoOperacion,
                MensajeDetalle = mensajeDetalle,
                ServicioOrigen = _servicioOrigen,
                FechaEvento = DateTime.UtcNow
            };

            if (_httpContextAccessor?.HttpContext != null)
            {
                evento.Usuario = ObtenerUsuarioAuditoria(_httpContextAccessor.HttpContext.User);
                evento.IpCliente = ObtenerIpCliente(_httpContextAccessor.HttpContext);
                evento.IdCompania = _httpContextAccessor.HttpContext.User.ObtenerIdCompania();
                evento.CorrelacionId = _httpContextAccessor.HttpContext.TraceIdentifier;

                var idUsuario = _httpContextAccessor.HttpContext.User.ObtenerIdUsuarioOpcional();
                if (idUsuario.HasValue && _obtenerNombrePerfil != null)
                    evento.Perfil = await _obtenerNombrePerfil.ObtenerNombrePerfilAsync(idUsuario.Value, cancellationToken);
            }
            else
            {
                evento.CorrelacionId = Guid.NewGuid().ToString();
            }

            await _auditoria.RegistrarEventoAsync(evento);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al registrar auditoría de consulta de reporte", ex, new Dictionary<string, string>
            {
                { ClaveTipoReporte, tipoReporte },
                { "Subreporte", subreporte ?? "N/A" }
            });
        }
    }

    /// <summary>
    /// Registra un evento de auditoría para exportación de reporte (incluye perfil del usuario vía gRPC Perfil).
    /// </summary>
    private async Task RegistrarAuditoriaExportacionAsync(
        RegistrarAuditoriaExportacionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_auditoria == null)
            return;

        try
        {
            var evento = new ReporteEvento
            {
                TipoReporte = request.TipoReporte,
                Subreporte = request.Subreporte,
                Accion = "Exportar",
                FiltrosAplicados = request.Filtros != null ? JsonSerializer.Serialize(request.Filtros, JsonSerializerOptions) : null,
                NombreArchivo = request.NombreArchivo,
                TamanoArchivoBytes = request.TamanoArchivoBytes,
                CantidadRegistros = request.CantidadRegistros,
                ResultadoOperacion = request.ResultadoOperacion,
                MensajeDetalle = request.MensajeDetalle,
                ServicioOrigen = _servicioOrigen,
                FechaEvento = DateTime.UtcNow
            };

            if (_httpContextAccessor?.HttpContext != null)
            {
                evento.Usuario = ObtenerUsuarioAuditoria(_httpContextAccessor.HttpContext.User);
                evento.IpCliente = ObtenerIpCliente(_httpContextAccessor.HttpContext);
                evento.IdCompania = _httpContextAccessor.HttpContext.User.ObtenerIdCompania();
                evento.CorrelacionId = _httpContextAccessor.HttpContext.TraceIdentifier;

                var idUsuario = _httpContextAccessor.HttpContext.User.ObtenerIdUsuarioOpcional();
                if (idUsuario.HasValue && _obtenerNombrePerfil != null)
                    evento.Perfil = await _obtenerNombrePerfil.ObtenerNombrePerfilAsync(idUsuario.Value, cancellationToken);
            }
            else
            {
                evento.CorrelacionId = Guid.NewGuid().ToString();
            }

            await _auditoria.RegistrarEventoAsync(evento);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al registrar auditoría de exportación de reporte", ex, new Dictionary<string, string>
            {
                { ClaveTipoReporte, request.TipoReporte },
                { "Subreporte", request.Subreporte ?? "N/A" }
            });
        }
    }

    /// <summary>
    /// Obtiene la IP del cliente para auditoría desde la conexión (S6932: sin acceso a request raw).
    /// Cuando la app está detrás de proxy, configurar ForwardedHeaders para que RemoteIpAddress refleje la IP real.
    /// </summary>
    private static string? ObtenerIpCliente(HttpContext context)
    {
        if (context?.Connection == null)
            return null;

        return context.Connection.RemoteIpAddress?.ToString();
    }

    /// <summary>
    /// Obtiene el usuario para auditoría desde varios claims del JWT (documento H1-RVD: "qué usuario generó el reporte").
    /// Orden: Name, Email, preferred_username, unique_name, sub.
    /// </summary>
    private static string? ObtenerUsuarioAuditoria(ClaimsPrincipal? user)
    {
        if (user == null)
            return null;

        var value = user.Identity?.Name
            ?? user.FindFirst(ClaimTypes.Email)?.Value
            ?? user.FindFirst("preferred_username")?.Value
            ?? user.FindFirst("unique_name")?.Value
            ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? user.FindFirst("sub")?.Value;

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    /// <summary>
    /// Genera el nombre del archivo con estructura: Rpt{TipoReporte}_{usuario}_{fecha}_{num}.xlsx
    /// </summary>
    private string GenerarNombreArchivoReporte(string nombreTipoReporte)
    {
        var usuario = ObtenerUsuarioAuditoria(_httpContextAccessor?.HttpContext?.User) ?? "anon";
        var caracteresInvalidos = Path.GetInvalidFileNameChars();
        usuario = string.IsNullOrEmpty(usuario) ? "anon" : string.Join("_", usuario.Split(caracteresInvalidos, StringSplitOptions.RemoveEmptyEntries));
        var fecha = DateTime.UtcNow.ToString("yyyyMMdd");
        var num = Random.Shared.Next(1000, 9999).ToString();
        return $"Rpt{nombreTipoReporte}_{usuario}_{fecha}_{num}{ExtensionXlsx}";
    }

    #endregion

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
        try
        {
            var respuestaRepositorio = await _casosDeUso.MovimientoAgencias.Consultar.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            var resultado = this.RespuestaDesdeRepositorio(respuestaRepositorio);
            
            // Registrar auditoría exitosa
            if (resultado is OkObjectResult)
            {
                var totalRegistros = ExtraerTotalRegistros(resultado);
                _ = RegistrarAuditoriaConsultaAsync(ReporteMovimientoAgencias, null, request, totalRegistros, ResultadoExitoso, null, cancellationToken);
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteMovimientoAgencias, null, request, null, ResultadoValidacionFallida, ex.Message, cancellationToken);
            _loggerEventGrid.Warning("Validacion fallida en consulta de movimiento de agencias", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(ReporteMovimientoAgencias, null, request, null, ResultadoError, ex.Message, cancellationToken);
            _loggerEventGrid.Error("Error al consultar movimiento de agencias", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    /// <summary>
    /// Exporta el Reporte de Movimiento de Agencias a Excel
    /// </summary>
    [HttpPost("movimiento-agencias/exportar")]
    [Tags("Reporte Movimiento Agencias")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteMovimientoAgencias(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
                request = request with { NombreArchivo = GenerarNombreArchivoReporte(nameof(TipoReporte.MovimientoAgencias)) };
            LogInicioExportacion(ReporteMovimientoAgencias, request);

            var errorValidacion = ValidarRequestExportacion(request);
            if (errorValidacion != null) return errorValidacion;

            var (archivoBytes, cantidadRegistros) = await _exportService.ExportAsync<ReporteMovimientoAgenciasExportarRequest, ReporteMovimientoAgenciasItemDto>(
                TipoReporte.MovimientoAgencias,
                request,
                cancellationToken);

            LogFinExportacion(ReporteMovimientoAgencias, request.NombreArchivo, archivoBytes.Length);
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(ReporteMovimientoAgencias, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, archivoBytes.Length, cantidadRegistros, ResultadoExitoso), cancellationToken);

            return File(archivoBytes, ContentTypeExcel, request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            return ManejarExcepcionValidacionExportacion(ex, ReporteMovimientoAgencias, request);
        }
        catch (Exception ex)
        {
            return ManejarExcepcionExportacion(ex, ReporteMovimientoAgencias, "Movimiento de Agencias", request);
        }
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
        return await EjecutarConsultaReporteAsync(
            request,
            async (req, pag, tamPag, ct) => await _casosDeUso.Siniestros.ConsultarSiniestros.EjecutarAsync(req, pag, tamPag, ct),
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
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteSiniestros(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        return await EjecutarExportacionReporteAsync<ReporteSiniestrosExportarRequest, ReporteSiniestrosItemDto>(
            request,
            TipoReporte.Siniestros,
            "Reporte de Siniestros",
            ReporteSiniestros,
            cancellationToken);
    }

    #endregion

    #region Métodos Helper para Eliminar Duplicación

    /// <summary>
    /// Maneja la consulta de un reporte con manejo de errores estándar y auditoría (logs + evento ReporteEvento).
    /// </summary>
    private async Task<IActionResult> EjecutarConsultaReporteAsync<TRequest, TItem>(
        TRequest request,
        Func<TRequest, int?, int?, CancellationToken, Task<RespuestaConsultaRepositorio<TItem>>> ejecutarConsulta,
        string nombreReporte,
        string tipoReporte,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuestaRepositorio = await ejecutarConsulta(request, pagina, tamanoPagina, cancellationToken);
            _ = RegistrarAuditoriaConsultaAsync(tipoReporte, null, request, respuestaRepositorio.TotalRegistros, ResultadoExitoso, null, cancellationToken);
            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(tipoReporte, null, request, null, ResultadoValidacionFallida, ex.Message, cancellationToken);
            _loggerEventGrid.Warning($"Validación fallida en consulta de {nombreReporte}", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaConsultaAsync(tipoReporte, null, request, null, ResultadoError, ex.Message, cancellationToken);
            _loggerEventGrid.Error($"Error al consultar {nombreReporte}", ex);
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    
    /// <summary>
    /// Maneja la exportación de un reporte con manejo de errores estándar y auditoría (logs + evento ReporteEvento).
    /// </summary>
    private async Task<IActionResult> EjecutarExportacionReporteAsync<TRequest, TItem>(
        ExportarReporteRequest request,
        TipoReporte tipoReporte,
        string nombreReporte,
        string tipoReporteAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
                request = request with { NombreArchivo = GenerarNombreArchivoReporte(tipoReporte.ToString()) };
            LogInicioExportacion(nombreReporte, request);

            var validacion = ValidarRequestExportacion(request);
            if (validacion != null)
            {
                _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(tipoReporteAuditoria, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, null, null, ResultadoValidacionFallida, "Validación de request fallida"), cancellationToken);
                return validacion;
            }

            var (archivoBytes, cantidadRegistros) = await _exportService.ExportAsync<TRequest, TItem>(
                tipoReporte,
                request,
                cancellationToken);

            LogFinExportacion(nombreReporte, request.NombreArchivo, archivoBytes.Length);
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(tipoReporteAuditoria, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, archivoBytes.Length, cantidadRegistros, ResultadoExitoso), cancellationToken);

            return File(
                archivoBytes,
                ContentTypeExcel,
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(tipoReporteAuditoria, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, null, null, ResultadoValidacionFallida, ex.Message), cancellationToken);
            _loggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _ = RegistrarAuditoriaExportacionAsync(new RegistrarAuditoriaExportacionRequest(tipoReporteAuditoria, null, ExtraerFiltrosParaAuditoria(request), request.NombreArchivo, null, null, ResultadoError, ex.Message), cancellationToken);
            _loggerEventGrid.Error($"Error al exportar {nombreReporte}", ex);
            return this.InternalServerError(MensajeErrorServidor);
        }
    }

    #endregion
}
