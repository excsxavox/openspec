using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Servicios;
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
    private const string MensajeErrorValidacionExportacion = "Error de validación en exportación: {Mensaje}";
    private const string MensajeErrorValidacionExportacionTexto = "Error de validación en exportación";
    private const string MensajeTipoExportacionNoSoportado = "Solo se soporta exportación a Excel por el momento";
    private const string MensajeTipoExportacionNoSoportadoLog = "Tipo de exportación no soportado";
    private const string MensajeNombreArchivoRequerido = "El nombre del archivo es requerido";
    private const string ExtensionXlsx = ".xlsx";
    private const string MensajeNombreArchivoDebeTenerExtension = "El nombre del archivo debe tener extensión .xlsx";
    private const string AccionExportar = "Exportar";
    private const string ContentTypeExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    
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
    private readonly string _servicioOrigen;

    public ReporteControlador(
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        ReporteCasosDeUsoAgrupados casosDeUso,
        ExportService exportService,
        IConfiguration configuration,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _casosDeUso = casosDeUso ?? throw new ArgumentNullException(nameof(casosDeUso));
        _exportService = exportService ?? throw new ArgumentNullException(nameof(exportService));
        _httpContextAccessor = httpContextAccessor;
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
                RegistrarAuditoriaConsulta("Ventas", null, request, totalRegistros, "Exitoso");
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaConsulta("Ventas", null, request, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning("Validacion fallida en consulta de ventas", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaConsulta("Ventas", null, request, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al consultar ventas", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar el Reporte de Ventas");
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
            _loggerEventGrid.Info("Exportación de reporte de ventas iniciada", new Dictionary<string, string>
            {
                { ClaveReporte, "Ventas" },
                { ClaveAccion, AccionExportar },
                { ClaveFormato, request.TipoExportacion.ToString() },
                { ClaveNombreArchivo, request.NombreArchivo }
            });

            // Validar que el tipo de exportación sea Excel (por ahora)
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

            var tipoReporte = TipoReporte.Ventas;

            var archivoBytes = await _exportService.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            _loggerEventGrid.Info("Exportación de reporte de ventas completada", new Dictionary<string, string>
            {
                { ClaveReporte, "Ventas" },
                { ClaveNombreArchivo, request.NombreArchivo },
                { ClaveTamanoBytes, archivoBytes.Length.ToString() }
            });

            RegistrarAuditoriaExportacion("Ventas", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, archivoBytes.Length, "Exitoso");

            return File(
                archivoBytes,
                ContentTypeExcel,
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaExportacion("Ventas", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaExportacion("Ventas", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al exportar reporte de ventas", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar el Reporte de Ventas");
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
                RegistrarAuditoriaConsulta("Totales", null, request, totalRegistros, "Exitoso");
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaConsulta("Totales", null, request, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning("Validacion fallida en consulta de totales", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaConsulta("Totales", null, request, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al consultar totales", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar el Reporte Total");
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
            _loggerEventGrid.Info("Exportación de reporte total iniciada", new Dictionary<string, string>
            {
                { ClaveReporte, "Total" },
                { ClaveAccion, AccionExportar },
                { ClaveFormato, request.TipoExportacion.ToString() },
                { ClaveNombreArchivo, request.NombreArchivo }
            });

            // Validar que el tipo de exportación sea Excel (por ahora)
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

            var tipoReporte = TipoReporte.Totales;

            var archivoBytes = await _exportService.ExportAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            _loggerEventGrid.Info("Exportación de reporte total completada", new Dictionary<string, string>
            {
                { ClaveReporte, "Total" },
                { ClaveNombreArchivo, request.NombreArchivo },
                { ClaveTamanoBytes, archivoBytes.Length.ToString() }
            });

            RegistrarAuditoriaExportacion("Totales", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, archivoBytes.Length, "Exitoso");

            return File(
                archivoBytes,
                ContentTypeExcel,
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaExportacion("Totales", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaExportacion("Totales", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al exportar reporte total", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar el Reporte Total");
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
                RegistrarAuditoriaConsulta("Cancelaciones", null, request, totalRegistros, "Exitoso");
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaConsulta("Cancelaciones", null, request, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning("Validacion fallida en consulta de cancelaciones", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaConsulta("Cancelaciones", null, request, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al consultar cancelaciones", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar el Reporte de Cancelaciones");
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
            _loggerEventGrid.Info("Exportación de reporte de cancelaciones iniciada", new Dictionary<string, string>
            {
                { ClaveReporte, "Cancelaciones" },
                { ClaveAccion, AccionExportar },
                { ClaveFormato, request.TipoExportacion.ToString() },
                { ClaveNombreArchivo, request.NombreArchivo }
            });

            // Validar que el tipo de exportación sea Excel (por ahora)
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

            var tipoReporte = TipoReporte.Cancelaciones;

            var archivoBytes = await _exportService.ExportAsync<ReporteCancelacionesExportarRequest, ReporteCancelacionesItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            _loggerEventGrid.Info("Exportación de reporte de cancelaciones completada", new Dictionary<string, string>
            {
                { ClaveReporte, "Cancelaciones" },
                { ClaveNombreArchivo, request.NombreArchivo },
                { ClaveTamanoBytes, archivoBytes.Length.ToString() }
            });

            RegistrarAuditoriaExportacion("Cancelaciones", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, archivoBytes.Length, "Exitoso");

            return File(
                archivoBytes,
                ContentTypeExcel,
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaExportacion("Cancelaciones", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaExportacion("Cancelaciones", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al exportar reporte de cancelaciones", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar el Reporte de Cancelaciones");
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
                { ClaveReporte, "VentasDesempeno" },
                { ClaveAccion, "ObtenerFiltros" }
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
            return this.ErrorDesdeExcepcion(ex, "Error al obtener filtros para el Reporte de Ventas y Desempeño");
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
                RegistrarAuditoriaConsulta("VentasDesempeno", null, request, totalRegistros, "Exitoso");
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaConsulta("VentasDesempeno", null, request, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning("Validacion fallida en consulta de ventas y desempeno", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaConsulta("VentasDesempeno", null, request, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al consultar ventas y desempeno", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar el Reporte de Ventas y Desempeño");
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
            _loggerEventGrid.Info("Exportación de reporte de ventas y desempeño iniciada", new Dictionary<string, string>
            {
                { ClaveReporte, "VentasDesempeno" },
                { ClaveAccion, AccionExportar },
                { ClaveFormato, request.TipoExportacion.ToString() },
                { ClaveNombreArchivo, request.NombreArchivo }
            });

            // Validar que el tipo de exportación sea Excel (por ahora)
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

            var tipoReporte = TipoReporte.VentasDesempeno;

            var archivoBytes = await _exportService.ExportAsync<ReporteVentasDesempenoExportarRequest, ReporteVentasDesempenoItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            _loggerEventGrid.Info("Exportacion de reporte de ventas y desempeno completada", new Dictionary<string, string>
            {
                { ClaveReporte, "VentasDesempeno" },
                { ClaveNombreArchivo, request.NombreArchivo },
                { ClaveTamanoBytes, archivoBytes.Length.ToString() }
            });

            RegistrarAuditoriaExportacion("VentasDesempeno", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, archivoBytes.Length, "Exitoso");

            return File(
                archivoBytes,
                ContentTypeExcel,
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaExportacion("VentasDesempeno", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaExportacion("VentasDesempeno", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al exportar reporte de ventas y desempeno", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar el Reporte de Ventas y Desempeño");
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
                { ClaveReporte, "CuotasCobradas" },
                { ClaveAccion, "ObtenerFiltros" }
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
            return this.ErrorDesdeExcepcion(ex, "Error al obtener filtros para el Reporte de Cuotas Cobradas");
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
                RegistrarAuditoriaConsulta("CuotasCobradas", null, request, totalRegistros, "Exitoso");
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaConsulta("CuotasCobradas", null, request, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning("Validacion fallida en consulta de cuotas cobradas", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaConsulta("CuotasCobradas", null, request, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al consultar cuotas cobradas", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar el Reporte de Cuotas Cobradas");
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
            // Construir el ExportarReporteRequest desde el body
            // Si los filtros vienen directamente en el body (no dentro de un objeto "filtros"),
            // los extraemos y los colocamos dentro de un objeto "filtros"
            request = ConstruirExportarReporteRequest(body);

            _loggerEventGrid.Info("Exportación de reporte de cuotas cobradas iniciada", new Dictionary<string, string>
            {
                { ClaveReporte, "CuotasCobradas" },
                { ClaveAccion, AccionExportar },
                { ClaveFormato, request.TipoExportacion.ToString() },
                { ClaveNombreArchivo, request.NombreArchivo }
            });

            // Validar que el tipo de exportación sea Excel (por ahora)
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

            var tipoReporte = TipoReporte.CuotasCobradas;

            var archivoBytes = await _exportService.ExportAsync<ReporteCuotasCobradasExportarRequest, ReporteCuotasCobradasItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            _loggerEventGrid.Info("Exportación de reporte de cuotas cobradas completada", new Dictionary<string, string>
            {
                { ClaveReporte, "CuotasCobradas" },
                { ClaveNombreArchivo, request.NombreArchivo },
                { ClaveTamanoBytes, archivoBytes.Length.ToString() }
            });

            RegistrarAuditoriaExportacion("CuotasCobradas", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, archivoBytes.Length, "Exitoso");

            return File(
                archivoBytes,
                ContentTypeExcel,
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaExportacion("CuotasCobradas", null, request?.Filtros.ValueKind != JsonValueKind.Null && request?.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request?.NombreArchivo ?? string.Empty, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaExportacion("CuotasCobradas", null, request?.Filtros.ValueKind != JsonValueKind.Null && request?.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request?.NombreArchivo ?? string.Empty, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al exportar reporte de cuotas cobradas", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar el Reporte de Cuotas Cobradas");
        }
    }

    /// <summary>
    /// Construye un ExportarReporteRequest desde el body JSON.
    /// Si los filtros vienen directamente en el body, los extrae y los coloca dentro de un objeto "filtros".
    /// </summary>
    private static ExportarReporteRequest ConstruirExportarReporteRequest(JsonElement body)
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
        
        Dictionary<string, string>? columnMappings = null;
        if (body.TryGetProperty("columnMappings", out var colMaps) && colMaps.ValueKind == JsonValueKind.Object)
        {
            columnMappings = JsonSerializer.Deserialize<Dictionary<string, string>>(colMaps.GetRawText());
        }

        return (tipoExportacion, nombreReporte, nombreArchivo, sponsorId, columnMappings);
    }

    private static JsonElement ConstruirFiltrosJsonElement(JsonElement body)
    {
        var camposExportarRequest = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "tipoExportacion",
            "nombreReporte",
            "nombreArchivo",
            "sponsorId",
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
                { ClaveReporte, "Alertas" },
                { ClaveAccion, "ObtenerFiltros" }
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
            return this.ErrorDesdeExcepcion(ex, "Error al obtener filtros para el Reporte de Alertas");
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
                RegistrarAuditoriaConsulta("Alertas", null, null, null, "ValidacionFallida", "El request es requerido");
                return this.BadRequest(MensajeErrorValidacion, "El request es requerido");
            }

            if (!ModelState.IsValid)
            {
                RegistrarAuditoriaConsulta("Alertas", request.TipoReporte.ToString(), request, null, "ValidacionFallida", "ModelState inválido");
                return this.BadRequest(ModelState);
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
                RegistrarAuditoriaConsulta("Alertas", request.TipoReporte.ToString(), request, null, "ValidacionFallida", $"Tipo de reporte '{request.TipoReporte}' no es válido");
                return this.BadRequest(MensajeErrorValidacion, $"Tipo de reporte '{request.TipoReporte}' no es válido");
            }

            // Registrar auditoría exitosa si el resultado es OK
            if (resultado is OkObjectResult)
            {
                var totalRegistros = ExtraerTotalRegistros(resultado);
                RegistrarAuditoriaConsulta("Alertas", request.TipoReporte.ToString(), request, totalRegistros, "Exitoso");
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaConsulta("Alertas", request?.TipoReporte.ToString(), request, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning("Validacion fallida en consulta unificada de alertas", new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { "TipoReporte", request?.TipoReporte.ToString() ?? "null" }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaConsulta("Alertas", request?.TipoReporte.ToString(), request, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al consultar reporte de alertas unificado", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { "TipoReporte", request?.TipoReporte.ToString() ?? "null" }
            });
            return this.ErrorDesdeExcepcion(ex, $"Error al consultar el Reporte de Alertas - {request?.TipoReporte.ToString() ?? "desconocido"}");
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
            _loggerEventGrid.Info("Exportación de reporte de alertas unificado iniciada", new Dictionary<string, string>
            {
                { ClaveReporte, request.TipoReporte.ToString() },
                { ClaveAccion, AccionExportar },
                { ClaveFormato, request.TipoExportacion.ToString() },
                { ClaveNombreArchivo, request.NombreArchivo }
            });

            if (request.TipoExportacion != ExportType.Excel)
            {
                RegistrarAuditoriaExportacion("Alertas", request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, null, "ValidacionFallida", "Tipo de exportación no soportado");
                return this.BadRequest(MensajeTipoExportacionNoSoportado);
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                RegistrarAuditoriaExportacion("Alertas", request.TipoReporte.ToString(), request.Filtros, null, null, "ValidacionFallida", "Nombre de archivo requerido");
                return this.BadRequest(MensajeNombreArchivoRequerido);
            }

            if (!request.NombreArchivo.EndsWith(ExtensionXlsx, StringComparison.OrdinalIgnoreCase))
            {
                RegistrarAuditoriaExportacion("Alertas", request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, null, "ValidacionFallida", "Extensión de archivo inválida");
                return this.BadRequest(MensajeNombreArchivoDebeTenerExtension);
            }

            var resultado = await (request.TipoReporte switch
            {
                TipoReporteAlertas.Reventas => ExportarReventasUnificado(request, cancellationToken),
                TipoReporteAlertas.CancelacionesCuota01 => ExportarCancelacionesCuota01Unificado(request, cancellationToken),
                TipoReporteAlertas.CancelacionesVendedor => ExportarCancelacionesVendedorUnificado(request, cancellationToken),
                TipoReporteAlertas.Devoluciones => ExportarDevolucionesUnificado(request, cancellationToken),
                _ => Task.FromResult<IActionResult>(this.BadRequest(MensajeErrorValidacion, $"Tipo de reporte '{request.TipoReporte}' no es válido"))
            });

            // Registrar auditoría exitosa si el resultado es FileResult
            if (resultado is FileContentResult fileResult)
            {
                RegistrarAuditoriaExportacion("Alertas", request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, fileResult.FileContents.Length, "Exitoso");
            }
            else if (resultado is BadRequestObjectResult)
            {
                RegistrarAuditoriaExportacion("Alertas", request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, null, "ValidacionFallida", "Tipo de reporte no válido");
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaExportacion("Alertas", request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { "TipoReporte", request.TipoReporte.ToString() }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaExportacion("Alertas", request.TipoReporte.ToString(), request.Filtros, request.NombreArchivo, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al exportar reporte de alertas unificado", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message },
                { "TipoReporte", request.TipoReporte.ToString() }
            });
            return this.ErrorDesdeExcepcion(ex, $"Error al exportar el Reporte de Alertas - {request.TipoReporte}");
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

    private async Task<IActionResult> ExportarReventasUnificado(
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

    private async Task<IActionResult> ExportarCancelacionesCuota01Unificado(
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

    private async Task<IActionResult> ExportarCancelacionesVendedorUnificado(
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

    private async Task<IActionResult> ExportarDevolucionesUnificado(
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

    private async Task<IActionResult> ExportarReporteGenerico(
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

        var archivoBytes = tipoReporte switch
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

        return File(archivoBytes, ContentTypeExcel, request.NombreArchivo);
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
    /// Registra un evento de auditoría para consulta de reporte
    /// </summary>
    private void RegistrarAuditoriaConsulta(
        string tipoReporte,
        string? subreporte,
        object? filtros,
        int? cantidadRegistros,
        string resultadoOperacion,
        string? mensajeDetalle = null)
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

            // Obtener usuario e IP desde HttpContext
            if (_httpContextAccessor?.HttpContext != null)
            {
                evento.Usuario = _httpContextAccessor.HttpContext.User?.Identity?.Name 
                    ?? _httpContextAccessor.HttpContext.User?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
                evento.IpCliente = _httpContextAccessor.HttpContext.Connection?.RemoteIpAddress?.ToString();
                evento.CorrelacionId = _httpContextAccessor.HttpContext.TraceIdentifier;
            }
            else
            {
                evento.CorrelacionId = Guid.NewGuid().ToString();
            }

            _ = _auditoria.RegistrarEventoAsync(evento).ContinueWith(t =>
            {
                if (t.IsFaulted)
                {
                    _loggerEventGrid.Error("Error al registrar auditoría de consulta de reporte", t.Exception, new Dictionary<string, string>
                    {
                        { "TipoReporte", tipoReporte },
                        { "Subreporte", subreporte ?? "N/A" }
                    });
                }
            }, TaskContinuationOptions.OnlyOnFaulted);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear evento de auditoría de consulta de reporte", ex, new Dictionary<string, string>
            {
                { "TipoReporte", tipoReporte }
            });
        }
    }

    /// <summary>
    /// Registra un evento de auditoría para exportación de reporte
    /// </summary>
    private void RegistrarAuditoriaExportacion(
        string tipoReporte,
        string? subreporte,
        object? filtros,
        string nombreArchivo,
        long? tamanoArchivoBytes,
        string resultadoOperacion,
        string? mensajeDetalle = null)
    {
        if (_auditoria == null)
            return;

        try
        {
            var evento = new ReporteEvento
            {
                TipoReporte = tipoReporte,
                Subreporte = subreporte,
                Accion = "Exportar",
                FiltrosAplicados = filtros != null ? JsonSerializer.Serialize(filtros, JsonSerializerOptions) : null,
                NombreArchivo = nombreArchivo,
                TamanoArchivoBytes = tamanoArchivoBytes,
                ResultadoOperacion = resultadoOperacion,
                MensajeDetalle = mensajeDetalle,
                ServicioOrigen = _servicioOrigen,
                FechaEvento = DateTime.UtcNow
            };

            // Obtener usuario e IP desde HttpContext
            if (_httpContextAccessor?.HttpContext != null)
            {
                evento.Usuario = _httpContextAccessor.HttpContext.User?.Identity?.Name 
                    ?? _httpContextAccessor.HttpContext.User?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
                evento.IpCliente = _httpContextAccessor.HttpContext.Connection?.RemoteIpAddress?.ToString();
                evento.CorrelacionId = _httpContextAccessor.HttpContext.TraceIdentifier;
            }
            else
            {
                evento.CorrelacionId = Guid.NewGuid().ToString();
            }

            _ = _auditoria.RegistrarEventoAsync(evento).ContinueWith(t =>
            {
                if (t.IsFaulted)
                {
                    _loggerEventGrid.Error("Error al registrar auditoría de exportación de reporte", t.Exception, new Dictionary<string, string>
                    {
                        { "TipoReporte", tipoReporte },
                        { "Subreporte", subreporte ?? "N/A" }
                    });
                }
            }, TaskContinuationOptions.OnlyOnFaulted);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear evento de auditoría de exportación de reporte", ex, new Dictionary<string, string>
            {
                { "TipoReporte", tipoReporte }
            });
        }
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
                RegistrarAuditoriaConsulta("MovimientoAgencias", null, request, totalRegistros, "Exitoso");
            }

            return resultado;
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaConsulta("MovimientoAgencias", null, request, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning("Validacion fallida en consulta de movimiento de agencias", new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaConsulta("MovimientoAgencias", null, request, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al consultar movimiento de agencias", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar el Reporte de Movimiento de Agencias");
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
            _loggerEventGrid.Info("Exportación de reporte de movimiento de agencias iniciada", new Dictionary<string, string>
            {
                { ClaveReporte, "MovimientoAgencias" },
                { ClaveAccion, AccionExportar },
                { ClaveFormato, request.TipoExportacion.ToString() },
                { ClaveNombreArchivo, request.NombreArchivo }
            });

            // Validar que el tipo de exportación sea Excel (por ahora)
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

            var tipoReporte = TipoReporte.MovimientoAgencias;

            var archivoBytes = await _exportService.ExportAsync<ReporteMovimientoAgenciasExportarRequest, ReporteMovimientoAgenciasItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            _loggerEventGrid.Info("Exportación de reporte de movimiento de agencias completada", new Dictionary<string, string>
            {
                { ClaveReporte, "MovimientoAgencias" },
                { ClaveNombreArchivo, request.NombreArchivo },
                { ClaveTamanoBytes, archivoBytes.Length.ToString() }
            });

            RegistrarAuditoriaExportacion("MovimientoAgencias", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, archivoBytes.Length, "Exitoso");

            return File(
                archivoBytes,
                ContentTypeExcel,
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            RegistrarAuditoriaExportacion("MovimientoAgencias", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, null, "ValidacionFallida", ex.Message);
            _loggerEventGrid.Warning(MensajeErrorValidacionExportacionTexto, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
        catch (Exception ex)
        {
            RegistrarAuditoriaExportacion("MovimientoAgencias", null, request.Filtros.ValueKind != JsonValueKind.Null && request.Filtros.ValueKind != JsonValueKind.Undefined ? JsonSerializer.Deserialize<object>(request.Filtros.GetRawText()) : null, request.NombreArchivo, null, "Error", ex.Message);
            _loggerEventGrid.Error("Error al exportar reporte de movimiento de agencias", ex, new Dictionary<string, string>
            {
                { ClaveError, ex.Message }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar el Reporte de Movimiento de Agencias");
        }
    }

    #endregion
}
