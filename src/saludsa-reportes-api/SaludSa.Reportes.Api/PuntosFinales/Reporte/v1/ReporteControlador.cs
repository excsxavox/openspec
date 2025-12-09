using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Reporte.v1;

/// <summary>
/// Controlador para gestión de reportes de SaludSa
/// </summary>
[ApiController]
[Route("api/reportes/v1")]
[Produces("application/json")]
public class ReporteControlador : ControllerBase
{
    private readonly ILogger<ReporteControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly ObtenerFiltrosVentasCasoDeUso _obtenerFiltrosCasoDeUso;
    private readonly ConsultarVentasCasoDeUso _consultarVentasCasoDeUso;

    public ReporteControlador(
        ILogger<ReporteControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        ObtenerFiltrosVentasCasoDeUso obtenerFiltrosCasoDeUso,
        ConsultarVentasCasoDeUso consultarVentasCasoDeUso)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
        _obtenerFiltrosCasoDeUso = obtenerFiltrosCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerFiltrosCasoDeUso));
        _consultarVentasCasoDeUso = consultarVentasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasCasoDeUso));
    }

    #region Endpoints - Reporte de Ventas

    /// <summary>
    /// Obtiene las opciones disponibles para los filtros del Reporte de Ventas
    /// </summary>
    [HttpGet("ventas/filtros")]
    [ProducesResponseType(typeof(RespuestaApi<ReporteVentasFiltrosDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<ReporteVentasFiltrosDto>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerFiltrosVentas(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo filtros para Reporte de Ventas");

            _loggerEventGrid.Info("Consulta de filtros de ventas", new Dictionary<string, string>
            {
                { "Reporte", "Ventas" },
                { "Accion", "ObtenerFiltros" }
            });

            var filtros = await _obtenerFiltrosCasoDeUso.EjecutarAsync(cancellationToken);

            return this.Ok(filtros, "Filtros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener filtros de ventas", ex);
            _logger.LogError(ex, "Error al obtener filtros: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener filtros para el Reporte de Ventas");
        }
    }

    /// <summary>
    /// Consulta el Reporte de Ventas con los filtros especificados (paginado)
    /// </summary>
    [HttpPost("ventas/consultar")]
    [ProducesResponseType(typeof(RespuestaApi<ReporteVentasConsultaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<ReporteVentasConsultaResponse>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi<ReporteVentasConsultaResponse>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarReporteVentas(
        [FromBody] ReporteVentasConsultaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando Reporte de Ventas - Página: {Pagina}, Tamaño: {TamanoPagina}", 
                request.Pagina, request.TamanoPagina);

            _loggerEventGrid.Info("Consulta de reporte de ventas", new Dictionary<string, string>
            {
                { "Reporte", "Ventas" },
                { "Accion", "Consultar" },
                { "Pagina", request.Pagina.ToString() },
                { "TamanoPagina", request.TamanoPagina.ToString() }
            });

            var resultado = await _consultarVentasCasoDeUso.EjecutarAsync(request, cancellationToken);

            return this.Ok(resultado, $"Consulta completada. Se encontraron {resultado.TotalRegistros} registros");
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
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaErrorDto), StatusCodes.Status400BadRequest)]
    public IActionResult ExportarReporteVentas([FromBody] ReporteVentasExportarRequest request)
    {
        _logger.LogInformation("Exportando Reporte de Ventas");

        _loggerEventGrid.Info("Exportación de reporte de ventas iniciada", new Dictionary<string, string>
        {
            { "Reporte", "Ventas" },
            { "Accion", "Exportar" },
            { "Formato", "Excel" }
        });

        var archivoBytes = System.Text.Encoding.UTF8.GetBytes("Datos dummy del reporte de ventas");
        var nombreArchivo = $"ReporteVentas_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

        return File(archivoBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
    }

    #endregion

    #region Endpoints - Reporte Total

    /// <summary>
    /// Obtiene las opciones disponibles para los filtros del Reporte Total
    /// </summary>
    [HttpGet("total/filtros")]
    [ProducesResponseType(typeof(ReporteTotalFiltrosDto), StatusCodes.Status200OK)]
    public IActionResult ObtenerFiltrosReporteTotal()
    {
        _logger.LogInformation("Obteniendo filtros para Reporte Total");

        _loggerEventGrid.Info("Consulta de filtros de reporte total", new Dictionary<string, string>
        {
            { "Reporte", "Total" },
            { "Accion", "ObtenerFiltros" }
        });

        var filtros = new ReporteTotalFiltrosDto(
            Sponsors: new List<SponsorFiltroDto> { new("1", "SPO001", "Sponsor ABC") },
            TiposProducto: new List<TipoProductoFiltroDto> { new("1", "Seguro Individual") },
            Productos: new List<ProductoFiltroDto> { new("1", "PROD001", "Producto Salud Plus", "1") },
            Planes: new List<PlanFiltroDto> { new("1", "PLAN001", "Plan Básico", "1") },
            Agencias: new List<AgenciaFiltroDto> { new("1", "AGE001", "Agencia Centro", "Quito", "Pichincha") },
            Ciudades: new List<CiudadFiltroDto> { new("Quito") },
            Provincias: new List<ProvinciaFiltroDto> { new("Pichincha") },
            TiposFecha: new List<TipoFechaDto>
            {
                new("venta", "Fecha de Venta"),
                new("cobro", "Fecha de Cobro")
            }
        );

        return Ok(filtros);
    }

    /// <summary>
    /// Cuenta los registros del Reporte Total
    /// </summary>
    [HttpPost("total/contar")]
    [ProducesResponseType(typeof(ReporteTotalContarResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaErrorDto), StatusCodes.Status400BadRequest)]
    public IActionResult ContarRegistrosReporteTotal([FromBody] ReporteTotalContarRequest request)
    {
        _logger.LogInformation("Contando registros para Reporte Total");

        _loggerEventGrid.Info("Conteo de registros reporte total", new Dictionary<string, string>
        {
            { "Reporte", "Total" },
            { "Accion", "Contar" },
            { "TipoFecha", request.TipoFecha ?? "no especificado" }
        });

        if (string.IsNullOrWhiteSpace(request.TipoFecha))
        {
            _loggerEventGrid.Warning("Validación fallida: tipo de fecha requerido");
            return BadRequest(new RespuestaErrorDto("El tipo de fecha es requerido"));
        }

        if (request.TipoFecha != "venta" && request.TipoFecha != "cobro")
        {
            _loggerEventGrid.Warning("Validación fallida: tipo de fecha inválido", new Dictionary<string, string>
            {
                { "TipoFechaRecibido", request.TipoFecha }
            });
            return BadRequest(new RespuestaErrorDto("El tipo de fecha debe ser 'venta' o 'cobro'"));
        }

        return Ok(new ReporteTotalContarResponse(
            TotalRegistros: 12345,
            Mensaje: "Se encontraron 12,345 registros"
        ));
    }

    /// <summary>
    /// Exporta el Reporte Total a Excel
    /// </summary>
    [HttpPost("total/exportar")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaErrorDto), StatusCodes.Status400BadRequest)]
    public IActionResult ExportarReporteTotal([FromBody] ReporteTotalExportarRequest request)
    {
        _logger.LogInformation("Exportando Reporte Total");

        _loggerEventGrid.Info("Exportación de reporte total iniciada", new Dictionary<string, string>
        {
            { "Reporte", "Total" },
            { "Accion", "Exportar" },
            { "TipoFecha", request.TipoFecha ?? "no especificado" }
        });

        if (string.IsNullOrWhiteSpace(request.TipoFecha))
        {
            _loggerEventGrid.Warning("Validación fallida: tipo de fecha requerido para exportar");
            return BadRequest(new RespuestaErrorDto("El tipo de fecha es requerido"));
        }

        var archivoBytes = System.Text.Encoding.UTF8.GetBytes("Datos dummy del reporte total");
        var nombreArchivo = $"ReporteTotal_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

        return File(archivoBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
    }

    #endregion
}
