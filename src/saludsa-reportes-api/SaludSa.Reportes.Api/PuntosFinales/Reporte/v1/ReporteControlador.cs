using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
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
    private readonly ILogger<ReporteControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly ConsultarVentasCasoDeUso _consultarVentasCasoDeUso;
    private readonly ConsultarTotalesCasoDeUso _consultarTotalesCasoDeUso;
    private readonly ConsultarCancelacionesCasoDeUso _consultarCancelacionesCasoDeUso;
    private readonly ObtenerFiltrosVentasDesempenoCasoDeUso _obtenerFiltrosDesempenoCasoDeUso;
    private readonly ConsultarVentasDesempenoCasoDeUso _consultarVentasDesempenoCasoDeUso;
    private readonly ObtenerFiltrosCuotasCobradasCasoDeUso _obtenerFiltrosCuotasCobradasCasoDeUso;
    private readonly ConsultarCuotasCobradasCasoDeUso _consultarCuotasCobradasCasoDeUso;
    private readonly ObtenerFiltrosAlertasCasoDeUso _obtenerFiltrosAlertasCasoDeUso;
    private readonly ConsultarAlertasReventasCasoDeUso _consultarAlertasReventasCasoDeUso;
    private readonly ConsultarAlertasCancelacionesCuota01CasoDeUso _consultarAlertasCancelacionesCuota01CasoDeUso;
    private readonly ConsultarAlertasCancelacionesVendedorCasoDeUso _consultarAlertasCancelacionesVendedorCasoDeUso;
    private readonly ConsultarAlertasDevolucionesCasoDeUso _consultarAlertasDevolucionesCasoDeUso;
    private readonly ExportService _exportService;

    public ReporteControlador(
        ILogger<ReporteControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        ConsultarVentasCasoDeUso consultarVentasCasoDeUso,
        ConsultarTotalesCasoDeUso consultarTotalesCasoDeUso,
        ConsultarCancelacionesCasoDeUso consultarCancelacionesCasoDeUso,
        ObtenerFiltrosVentasDesempenoCasoDeUso obtenerFiltrosDesempenoCasoDeUso,
        ConsultarVentasDesempenoCasoDeUso consultarVentasDesempenoCasoDeUso,
        ObtenerFiltrosCuotasCobradasCasoDeUso obtenerFiltrosCuotasCobradasCasoDeUso,
        ConsultarCuotasCobradasCasoDeUso consultarCuotasCobradasCasoDeUso,
        ObtenerFiltrosAlertasCasoDeUso obtenerFiltrosAlertasCasoDeUso,
        ConsultarAlertasReventasCasoDeUso consultarAlertasReventasCasoDeUso,
        ConsultarAlertasCancelacionesCuota01CasoDeUso consultarAlertasCancelacionesCuota01CasoDeUso,
        ConsultarAlertasCancelacionesVendedorCasoDeUso consultarAlertasCancelacionesVendedorCasoDeUso,
        ConsultarAlertasDevolucionesCasoDeUso consultarAlertasDevolucionesCasoDeUso,
        ExportService exportService)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
        _consultarVentasCasoDeUso = consultarVentasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCasoDeUso));
        _consultarTotalesCasoDeUso = consultarTotalesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarTotalesCasoDeUso));
        _consultarCancelacionesCasoDeUso = consultarCancelacionesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCancelacionesCasoDeUso));
        _obtenerFiltrosDesempenoCasoDeUso = obtenerFiltrosDesempenoCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerFiltrosDesempenoCasoDeUso));
        _consultarVentasDesempenoCasoDeUso = consultarVentasDesempenoCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasDesempenoCasoDeUso));
        _obtenerFiltrosCuotasCobradasCasoDeUso = obtenerFiltrosCuotasCobradasCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerFiltrosCuotasCobradasCasoDeUso));
        _consultarCuotasCobradasCasoDeUso = consultarCuotasCobradasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCuotasCobradasCasoDeUso));
        _obtenerFiltrosAlertasCasoDeUso = obtenerFiltrosAlertasCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerFiltrosAlertasCasoDeUso));
        _consultarAlertasReventasCasoDeUso = consultarAlertasReventasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarAlertasReventasCasoDeUso));
        _consultarAlertasCancelacionesCuota01CasoDeUso = consultarAlertasCancelacionesCuota01CasoDeUso ?? throw new ArgumentNullException(nameof(consultarAlertasCancelacionesCuota01CasoDeUso));
        _consultarAlertasCancelacionesVendedorCasoDeUso = consultarAlertasCancelacionesVendedorCasoDeUso ?? throw new ArgumentNullException(nameof(consultarAlertasCancelacionesVendedorCasoDeUso));
        _consultarAlertasDevolucionesCasoDeUso = consultarAlertasDevolucionesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarAlertasDevolucionesCasoDeUso));
        _exportService = exportService ?? throw new ArgumentNullException(nameof(exportService));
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
            var respuestaRepositorio = await _consultarVentasCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Validación fallida en consulta de ventas", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en consulta: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas", ex);
            _logger.LogError(ex, "Error al consultar ventas: {Mensaje}", ex.Message);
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
                { "Reporte", "Ventas" },
                { "Accion", "Exportar" },
                { "Formato", request.TipoExportacion.ToString() },
                { "NombreArchivo", request.NombreArchivo }
            });

            // Validar que el tipo de exportación sea Excel (por ahora)
            if (request.TipoExportacion != ExportType.Excel)
            {
                _loggerEventGrid.Warning("Tipo de exportación no soportado", new Dictionary<string, string>
                {
                    { "TipoExportacion", request.TipoExportacion.ToString() }
                });
                return this.BadRequest("Solo se soporta exportación a Excel por el momento");
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                return this.BadRequest("El nombre del archivo es requerido");
            }

            if (!request.NombreArchivo.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return this.BadRequest("El nombre del archivo debe tener extensión .xlsx");
            }

            var tipoReporte = TipoReporte.Ventas;

            var archivoBytes = await _exportService.ExportAsync<ReporteVentasExportarRequest, ReporteVentasItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            _loggerEventGrid.Info("Exportación de reporte de ventas completada", new Dictionary<string, string>
            {
                { "Reporte", "Ventas" },
                { "NombreArchivo", request.NombreArchivo },
                { "TamañoBytes", archivoBytes.Length.ToString() }
            });

            return File(
                archivoBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Error de validación en exportación", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en exportación: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar reporte de ventas", ex);
            _logger.LogError(ex, "Error al exportar reporte de ventas: {Mensaje}", ex.Message);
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

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                var respuesta = await _consultarTotalesCasoDeUso.EjecutarAsync(
                    request,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var respuestaApi = RespuestaPaginadaHelper.CrearRespuestaExito(
                    datos: respuesta.Datos,
                    totalRegistros: respuesta.Paginado.TotalRegistros,
                    paginaActual: respuesta.Paginado.PaginaActual,
                    tamanoPagina: respuesta.Paginado.TamanoPagina,
                    mensaje: "Consulta completada exitosamente"
                );

                return this.Respuesta(respuestaApi);
            }
            else
            {
                var datos = await _consultarTotalesCasoDeUso.EjecutarAsync(
                    request,
                    1,
                    int.MaxValue,
                    cancellationToken);

                var respuestaApi = RespuestaPaginadaHelper.CrearRespuestaSinPaginacion(
                    datos: datos.Datos,
                    mensaje: "Consulta completada exitosamente"
                );

                return this.Respuesta(respuestaApi);
            }
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Validación fallida en consulta de totales", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en consulta: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar totales", ex);
            _logger.LogError(ex, "Error al consultar totales: {Mensaje}", ex.Message);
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
                { "Reporte", "Total" },
                { "Accion", "Exportar" },
                { "Formato", request.TipoExportacion.ToString() },
                { "NombreArchivo", request.NombreArchivo }
            });

            // Validar que el tipo de exportación sea Excel (por ahora)
            if (request.TipoExportacion != ExportType.Excel)
            {
                _loggerEventGrid.Warning("Tipo de exportación no soportado", new Dictionary<string, string>
                {
                    { "TipoExportacion", request.TipoExportacion.ToString() }
                });
                return this.BadRequest("Solo se soporta exportación a Excel por el momento");
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                return this.BadRequest("El nombre del archivo es requerido");
            }

            if (!request.NombreArchivo.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return this.BadRequest("El nombre del archivo debe tener extensión .xlsx");
            }

            var tipoReporte = TipoReporte.Totales;

            var archivoBytes = await _exportService.ExportAsync<ReporteTotalExportarRequest, ReporteTotalItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            _loggerEventGrid.Info("Exportación de reporte total completada", new Dictionary<string, string>
            {
                { "Reporte", "Total" },
                { "NombreArchivo", request.NombreArchivo },
                { "TamañoBytes", archivoBytes.Length.ToString() }
            });

            return File(
                archivoBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Error de validación en exportación", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en exportación: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar reporte total", ex);
            _logger.LogError(ex, "Error al exportar reporte total: {Mensaje}", ex.Message);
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
            var respuestaRepositorio = await _consultarCancelacionesCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Validación fallida en consulta de cancelaciones", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en consulta: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar cancelaciones", ex);
            _logger.LogError(ex, "Error al consultar cancelaciones: {Mensaje}", ex.Message);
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
                { "Reporte", "Cancelaciones" },
                { "Accion", "Exportar" },
                { "Formato", request.TipoExportacion.ToString() },
                { "NombreArchivo", request.NombreArchivo }
            });

            // Validar que el tipo de exportación sea Excel (por ahora)
            if (request.TipoExportacion != ExportType.Excel)
            {
                _loggerEventGrid.Warning("Tipo de exportación no soportado", new Dictionary<string, string>
                {
                    { "TipoExportacion", request.TipoExportacion.ToString() }
                });
                return this.BadRequest("Solo se soporta exportación a Excel por el momento");
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                return this.BadRequest("El nombre del archivo es requerido");
            }

            if (!request.NombreArchivo.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return this.BadRequest("El nombre del archivo debe tener extensión .xlsx");
            }

            var tipoReporte = TipoReporte.Cancelaciones;

            var archivoBytes = await _exportService.ExportAsync<ReporteCancelacionesExportarRequest, ReporteCancelacionesItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            _loggerEventGrid.Info("Exportación de reporte de cancelaciones completada", new Dictionary<string, string>
            {
                { "Reporte", "Cancelaciones" },
                { "NombreArchivo", request.NombreArchivo },
                { "TamañoBytes", archivoBytes.Length.ToString() }
            });

            return File(
                archivoBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Error de validación en exportación", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en exportación: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar reporte de cancelaciones", ex);
            _logger.LogError(ex, "Error al exportar reporte de cancelaciones: {Mensaje}", ex.Message);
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
                { "Reporte", "VentasDesempeno" },
                { "Accion", "ObtenerFiltros" }
            });

            var filtros = await _obtenerFiltrosDesempenoCasoDeUso.EjecutarAsync(cancellationToken);

            return this.Ok(filtros, "Filtros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener filtros de ventas y desempeño", ex);
            _logger.LogError(ex, "Error al obtener filtros: {Mensaje}", ex.Message);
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
            var respuestaRepositorio = await _consultarVentasDesempenoCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Validación fallida en consulta de ventas y desempeño", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en consulta: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas y desempeño", ex);
            _logger.LogError(ex, "Error al consultar ventas y desempeño: {Mensaje}", ex.Message);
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
                { "Reporte", "VentasDesempeno" },
                { "Accion", "Exportar" },
                { "Formato", request.TipoExportacion.ToString() },
                { "NombreArchivo", request.NombreArchivo }
            });

            // Validar que el tipo de exportación sea Excel (por ahora)
            if (request.TipoExportacion != ExportType.Excel)
            {
                _loggerEventGrid.Warning("Tipo de exportación no soportado", new Dictionary<string, string>
                {
                    { "TipoExportacion", request.TipoExportacion.ToString() }
                });
                return this.BadRequest("Solo se soporta exportación a Excel por el momento");
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                return this.BadRequest("El nombre del archivo es requerido");
            }

            if (!request.NombreArchivo.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return this.BadRequest("El nombre del archivo debe tener extensión .xlsx");
            }

            var tipoReporte = TipoReporte.VentasDesempeno;

            var archivoBytes = await _exportService.ExportAsync<ReporteVentasDesempenoExportarRequest, ReporteVentasDesempenoItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            _loggerEventGrid.Info("Exportación de reporte de ventas y desempeño completada", new Dictionary<string, string>
            {
                { "Reporte", "VentasDesempeno" },
                { "NombreArchivo", request.NombreArchivo },
                { "TamañoBytes", archivoBytes.Length.ToString() }
            });

            return File(
                archivoBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Error de validación en exportación", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en exportación: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar reporte de ventas y desempeño", ex);
            _logger.LogError(ex, "Error al exportar reporte de ventas y desempeño: {Mensaje}", ex.Message);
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
                { "Reporte", "CuotasCobradas" },
                { "Accion", "ObtenerFiltros" }
            });

            var filtros = await _obtenerFiltrosCuotasCobradasCasoDeUso.EjecutarAsync(cancellationToken);

            return this.Ok(filtros, "Filtros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener filtros de cuotas cobradas", ex);
            _logger.LogError(ex, "Error al obtener filtros: {Mensaje}", ex.Message);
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
            var respuestaRepositorio = await _consultarCuotasCobradasCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Validación fallida en consulta de cuotas cobradas", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en consulta: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar cuotas cobradas", ex);
            _logger.LogError(ex, "Error al consultar cuotas cobradas: {Mensaje}", ex.Message);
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
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Exportación de reporte de cuotas cobradas iniciada", new Dictionary<string, string>
            {
                { "Reporte", "CuotasCobradas" },
                { "Accion", "Exportar" },
                { "Formato", request.TipoExportacion.ToString() },
                { "NombreArchivo", request.NombreArchivo }
            });

            // Validar que el tipo de exportación sea Excel (por ahora)
            if (request.TipoExportacion != ExportType.Excel)
            {
                _loggerEventGrid.Warning("Tipo de exportación no soportado", new Dictionary<string, string>
                {
                    { "TipoExportacion", request.TipoExportacion.ToString() }
                });
                return this.BadRequest("Solo se soporta exportación a Excel por el momento");
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                return this.BadRequest("El nombre del archivo es requerido");
            }

            if (!request.NombreArchivo.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return this.BadRequest("El nombre del archivo debe tener extensión .xlsx");
            }

            var tipoReporte = TipoReporte.CuotasCobradas;

            var archivoBytes = await _exportService.ExportAsync<ReporteCuotasCobradasExportarRequest, ReporteCuotasCobradasItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            _loggerEventGrid.Info("Exportación de reporte de cuotas cobradas completada", new Dictionary<string, string>
            {
                { "Reporte", "CuotasCobradas" },
                { "NombreArchivo", request.NombreArchivo },
                { "TamañoBytes", archivoBytes.Length.ToString() }
            });

            return File(
                archivoBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Error de validación en exportación", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en exportación: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar reporte de cuotas cobradas", ex);
            _logger.LogError(ex, "Error al exportar reporte de cuotas cobradas: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al exportar el Reporte de Cuotas Cobradas");
        }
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
                { "Reporte", "Alertas" },
                { "Accion", "ObtenerFiltros" }
            });

            var filtros = await _obtenerFiltrosAlertasCasoDeUso.EjecutarAsync(cancellationToken);

            return this.Ok(filtros, "Filtros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener filtros de alertas", ex);
            _logger.LogError(ex, "Error al obtener filtros: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener filtros para el Reporte de Alertas");
        }
    }

    /// <summary>
    /// Consulta el Reporte de Alertas - Re-ventas con los filtros especificados.
    /// Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada.
    /// Si NO se proporcionan, se retornan todos los datos sin paginación.
    /// </summary>
    [HttpPost("reventas/consultar")]
    [Tags("Reporte Alertas")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteAlertasReventasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteAlertasReventasItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteAlertasReventas(
        [FromBody] ReporteAlertasReventasConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuestaRepositorio = await _consultarAlertasReventasCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Validación fallida en consulta de reventas", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en consulta: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar reventas", ex);
            _logger.LogError(ex, "Error al consultar reventas: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar el Reporte de Alertas - Re-ventas");
        }
    }

    /// <summary>
    /// Exporta el Reporte de Alertas - Re-ventas a Excel
    /// </summary>
    [HttpPost("reventas/exportar")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteAlertasReventas(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Exportación de reporte de reventas iniciada", new Dictionary<string, string>
            {
                { "Reporte", "AlertasReventas" },
                { "Accion", "Exportar" },
                { "Formato", request.TipoExportacion.ToString() },
                { "NombreArchivo", request.NombreArchivo }
            });

            if (request.TipoExportacion != ExportType.Excel)
            {
                return this.BadRequest("Solo se soporta exportación a Excel por el momento");
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                return this.BadRequest("El nombre del archivo es requerido");
            }

            if (!request.NombreArchivo.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return this.BadRequest("El nombre del archivo debe tener extensión .xlsx");
            }

            var tipoReporte = TipoReporte.AlertasReventas;

            var archivoBytes = await _exportService.ExportAsync<ReporteAlertasReventasExportarRequest, ReporteAlertasReventasItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            return File(
                archivoBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Error de validación en exportación", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en exportación: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar reporte de reventas", ex);
            _logger.LogError(ex, "Error al exportar reporte de reventas: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al exportar el Reporte de Alertas - Re-ventas");
        }
    }

    /// <summary>
    /// Consulta el Reporte de Alertas - Cancelaciones Cuota 0 y 1 con los filtros especificados.
    /// Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada.
    /// Si NO se proporcionan, se retornan todos los datos sin paginación.
    /// </summary>
    [HttpPost("cancelaciones-cuota01/consultar")]
    [Tags("Reporte Alertas")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteAlertasCancelacionesCuota01ItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteAlertasCancelacionesCuota01ItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteAlertasCancelacionesCuota01(
        [FromBody] ReporteAlertasCancelacionesCuota01ConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuestaRepositorio = await _consultarAlertasCancelacionesCuota01CasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Validación fallida en consulta de cancelaciones cuota 01", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en consulta: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar cancelaciones cuota 01", ex);
            _logger.LogError(ex, "Error al consultar cancelaciones cuota 01: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar el Reporte de Alertas - Cancelaciones Cuota 0 y 1");
        }
    }

    /// <summary>
    /// Exporta el Reporte de Alertas - Cancelaciones Cuota 0 y 1 a Excel
    /// </summary>
    [HttpPost("cancelaciones-cuota01/exportar")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteAlertasCancelacionesCuota01(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Exportación de reporte de cancelaciones cuota 01 iniciada", new Dictionary<string, string>
            {
                { "Reporte", "AlertasCancelacionesCuota01" },
                { "Accion", "Exportar" },
                { "Formato", request.TipoExportacion.ToString() },
                { "NombreArchivo", request.NombreArchivo }
            });

            if (request.TipoExportacion != ExportType.Excel)
            {
                return this.BadRequest("Solo se soporta exportación a Excel por el momento");
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                return this.BadRequest("El nombre del archivo es requerido");
            }

            if (!request.NombreArchivo.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return this.BadRequest("El nombre del archivo debe tener extensión .xlsx");
            }

            var tipoReporte = TipoReporte.AlertasCancelacionesCuota01;

            var archivoBytes = await _exportService.ExportAsync<ReporteAlertasCancelacionesCuota01ExportarRequest, ReporteAlertasCancelacionesCuota01ItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            return File(
                archivoBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Error de validación en exportación", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en exportación: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar reporte de cancelaciones cuota 01", ex);
            _logger.LogError(ex, "Error al exportar reporte de cancelaciones cuota 01: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al exportar el Reporte de Alertas - Cancelaciones Cuota 0 y 1");
        }
    }

    /// <summary>
    /// Consulta el Reporte de Alertas - Cancelaciones por Vendedor con los filtros especificados.
    /// Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada.
    /// Si NO se proporcionan, se retornan todos los datos sin paginación.
    /// </summary>
    [HttpPost("cancelaciones-vendedor/consultar")]
    [Tags("Reporte Alertas")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteAlertasCancelacionesVendedorItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteAlertasCancelacionesVendedorItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteAlertasCancelacionesVendedor(
        [FromBody] ReporteAlertasCancelacionesVendedorConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuestaRepositorio = await _consultarAlertasCancelacionesVendedorCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Validación fallida en consulta de cancelaciones vendedor", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en consulta: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar cancelaciones vendedor", ex);
            _logger.LogError(ex, "Error al consultar cancelaciones vendedor: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar el Reporte de Alertas - Cancelaciones por Vendedor");
        }
    }

    /// <summary>
    /// Exporta el Reporte de Alertas - Cancelaciones por Vendedor a Excel
    /// </summary>
    [HttpPost("cancelaciones-vendedor/exportar")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteAlertasCancelacionesVendedor(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Exportación de reporte de cancelaciones vendedor iniciada", new Dictionary<string, string>
            {
                { "Reporte", "AlertasCancelacionesVendedor" },
                { "Accion", "Exportar" },
                { "Formato", request.TipoExportacion.ToString() },
                { "NombreArchivo", request.NombreArchivo }
            });

            if (request.TipoExportacion != ExportType.Excel)
            {
                return this.BadRequest("Solo se soporta exportación a Excel por el momento");
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                return this.BadRequest("El nombre del archivo es requerido");
            }

            if (!request.NombreArchivo.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return this.BadRequest("El nombre del archivo debe tener extensión .xlsx");
            }

            var tipoReporte = TipoReporte.AlertasCancelacionesVendedor;

            var archivoBytes = await _exportService.ExportAsync<ReporteAlertasCancelacionesVendedorExportarRequest, ReporteAlertasCancelacionesVendedorItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            return File(
                archivoBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Error de validación en exportación", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en exportación: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar reporte de cancelaciones vendedor", ex);
            _logger.LogError(ex, "Error al exportar reporte de cancelaciones vendedor: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al exportar el Reporte de Alertas - Cancelaciones por Vendedor");
        }
    }

    /// <summary>
    /// Consulta el Reporte de Alertas - Devoluciones con los filtros especificados.
    /// Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada.
    /// Si NO se proporcionan, se retornan todos los datos sin paginación.
    /// </summary>
    [HttpPost("devoluciones/consultar")]
    [Tags("Reporte Alertas")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ReporteAlertasDevolucionesItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ReporteAlertasDevolucionesItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteAlertasDevoluciones(
        [FromBody] ReporteAlertasDevolucionesConsultaRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuestaRepositorio = await _consultarAlertasDevolucionesCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Validación fallida en consulta de devoluciones", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en consulta: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar devoluciones", ex);
            _logger.LogError(ex, "Error al consultar devoluciones: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar el Reporte de Alertas - Devoluciones");
        }
    }

    /// <summary>
    /// Exporta el Reporte de Alertas - Devoluciones a Excel
    /// </summary>
    [HttpPost("devoluciones/exportar")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarReporteAlertasDevoluciones(
        [FromBody] ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Exportación de reporte de devoluciones iniciada", new Dictionary<string, string>
            {
                { "Reporte", "AlertasDevoluciones" },
                { "Accion", "Exportar" },
                { "Formato", request.TipoExportacion.ToString() },
                { "NombreArchivo", request.NombreArchivo }
            });

            if (request.TipoExportacion != ExportType.Excel)
            {
                return this.BadRequest("Solo se soporta exportación a Excel por el momento");
            }

            if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            {
                return this.BadRequest("El nombre del archivo es requerido");
            }

            if (!request.NombreArchivo.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return this.BadRequest("El nombre del archivo debe tener extensión .xlsx");
            }

            var tipoReporte = TipoReporte.AlertasDevoluciones;

            var archivoBytes = await _exportService.ExportAsync<ReporteAlertasDevolucionesExportarRequest, ReporteAlertasDevolucionesItemDto>(
                tipoReporte,
                request,
                cancellationToken);

            return File(
                archivoBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                request.NombreArchivo);
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Warning("Error de validación en exportación", new Dictionary<string, string>
            {
                { "Error", ex.Message }
            });
            _logger.LogWarning(ex, "Error de validación en exportación: {Mensaje}", ex.Message);
            return this.BadRequest("Error de validación", ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar reporte de devoluciones", ex);
            _logger.LogError(ex, "Error al exportar reporte de devoluciones: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al exportar el Reporte de Alertas - Devoluciones");
        }
    }

    #endregion
}
