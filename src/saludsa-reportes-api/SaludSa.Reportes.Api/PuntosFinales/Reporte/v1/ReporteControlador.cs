using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.DTOs;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;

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

    public ReporteControlador(
        ILogger<ReporteControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
    {
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
    }

    #region Endpoints - Reporte de Ventas

    /// <summary>
    /// Obtiene las opciones disponibles para los filtros del Reporte de Ventas
    /// </summary>
    [HttpGet("ventas/filtros")]
    [ProducesResponseType(typeof(ReporteVentasFiltrosDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaErrorDto), StatusCodes.Status500InternalServerError)]
    public IActionResult ObtenerFiltrosVentas()
    {
        _logger.LogInformation("Obteniendo filtros para Reporte de Ventas");

        _loggerEventGrid.Info("Consulta de filtros de ventas", new Dictionary<string, string>
        {
            { "Reporte", "Ventas" },
            { "Accion", "ObtenerFiltros" }
        });

        var filtros = new ReporteVentasFiltrosDto(
            Sponsors: new List<SponsorFiltroDto>
            {
                new("1", "SPO001", "Sponsor ABC"),
                new("2", "SPO002", "Sponsor XYZ")
            },
            TiposProducto: new List<TipoProductoFiltroDto>
            {
                new("1", "Seguro Individual"),
                new("2", "Seguro Colectivo")
            },
            Productos: new List<ProductoFiltroDto>
            {
                new("1", "PROD001", "Producto Salud Plus", "1"),
                new("2", "PROD002", "Producto Salud Premium", "1")
            },
            Planes: new List<PlanFiltroDto>
            {
                new("1", "PLAN001", "Plan Básico", "1"),
                new("2", "PLAN002", "Plan Premium", "1")
            },
            Agencias: new List<AgenciaFiltroDto>
            {
                new("1", "AGE001", "Agencia Centro", "Quito", "Pichincha"),
                new("2", "AGE002", "Agencia Norte", "Guayaquil", "Guayas")
            },
            Ciudades: new List<CiudadFiltroDto>
            {
                new("Quito"),
                new("Guayaquil"),
                new("Cuenca")
            },
            Provincias: new List<ProvinciaFiltroDto>
            {
                new("Pichincha"),
                new("Guayas"),
                new("Azuay")
            }
        );

        return Ok(filtros);
    }

    /// <summary>
    /// Consulta el Reporte de Ventas con los filtros especificados (paginado)
    /// </summary>
    [HttpPost("ventas/consultar")]
    [ProducesResponseType(typeof(ReporteVentasConsultaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaErrorDto), StatusCodes.Status500InternalServerError)]
    public IActionResult ConsultarReporteVentas([FromBody] ReporteVentasConsultaRequest request)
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

        if (request.Pagina < 1)
        {
            _loggerEventGrid.Warning("Validación fallida: página inválida", new Dictionary<string, string>
            {
                { "Pagina", request.Pagina.ToString() }
            });
            return BadRequest(new RespuestaErrorDto("La página debe ser mayor a 0"));
        }

        if (request.TamanoPagina < 1 || request.TamanoPagina > 100)
        {
            _loggerEventGrid.Warning("Validación fallida: tamaño de página inválido");
            return BadRequest(new RespuestaErrorDto("El tamaño de página debe estar entre 1 y 100"));
        }

        var datos = new List<ReporteVentasItemDto>
        {
            new(
                Sponsor: "Sponsor ABC",
                TipoProducto: "Seguro Individual",
                Producto: "Producto Salud Plus",
                Plan: "Plan Básico",
                Agencia: "Agencia Centro",
                Ciudad: "Quito",
                Provincia: "Pichincha",
                Ejecutivo: "Juan Pérez",
                Identificacion: "1234567890",
                Titular: "María García",
                FechaVenta: DateTime.Now.AddMonths(-2),
                VigenciaDesde: DateTime.Now.AddMonths(-1),
                VigenciaHasta: DateTime.Now.AddMonths(11),
                Prima: 150.00m,
                FormaPago: "Mensual"
            )
        };

        var totalRegistros = 50;
        var totalPaginas = (int)Math.Ceiling(totalRegistros / (double)request.TamanoPagina);

        return Ok(new ReporteVentasConsultaResponse(
            Datos: datos,
            TotalRegistros: totalRegistros,
            PaginaActual: request.Pagina,
            TamanoPagina: request.TamanoPagina,
            TotalPaginas: totalPaginas
        ));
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

    #region Endpoints - Ejemplo API Externa (Auditoría)

    /// <summary>
    /// Endpoint de ejemplo que simula una llamada a API externa y registra auditoría.
    /// Demuestra el uso de ApiExternaEvento según el documento de auditoría.
    /// </summary>
    [HttpGet("ejemplo-api-externa")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> EjemploApiExterna()
    {
        _logger.LogInformation("Ejecutando ejemplo de llamada a API externa");

        // Simular request a API externa
        var requestPayload = new { cuenta = "****9044", monto = 150.50m };
        var fechaRequest = DateTime.UtcNow;

        // Simular tiempo de respuesta (en producción sería la llamada real)
        await Task.Delay(100); // Simular latencia de red

        // Simular response de API externa
        var responsePayload = new { codigo = "00", mensaje = "Aprobado", transaccionId = Guid.NewGuid().ToString() };
        var fechaResponse = DateTime.UtcNow;

        // Crear evento de auditoría para API externa
        var eventoApiExterna = new ApiExternaEvento
        {
            NombreApiExterna = "ServicioBancario",
            UrlRequest = "https://api.banco-ejemplo.com/transferencias",
            MetodoHttp = "POST",
            PayloadRequest = JsonSerializer.Serialize(requestPayload),
            PayloadResponse = JsonSerializer.Serialize(responsePayload),
            ResultadoHttp = 200,
            FechaHoraRequest = fechaRequest,
            FechaHoraResponse = fechaResponse,
            Exito = true
        };

        // Registrar el evento de auditoría
        await _auditoria.RegistrarEventoAsync(eventoApiExterna);

        _loggerEventGrid.Info("Llamada a API externa completada", new Dictionary<string, string>
        {
            { "ApiExterna", "ServicioBancario" },
            { "TiempoRespuestaMs", eventoApiExterna.TiempoRespuestaMs.ToString() },
            { "Exito", "true" }
        });

        return Ok(new
        {
            mensaje = "Ejemplo de API externa ejecutado exitosamente",
            tiempoRespuestaMs = eventoApiExterna.TiempoRespuestaMs,
            auditoriaRegistrada = true,
            nota = "Revisa la tabla AuditoriaEventos en Azure Table Storage"
        });
    }

    /// <summary>
    /// Endpoint de ejemplo que simula una llamada fallida a API externa.
    /// </summary>
    [HttpGet("ejemplo-api-externa-fallida")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> EjemploApiExternaFallida()
    {
        _logger.LogInformation("Ejecutando ejemplo de llamada fallida a API externa");

        var requestPayload = new { cuenta = "****1234", monto = 50000.00m };
        var fechaRequest = DateTime.UtcNow;

        await Task.Delay(200); // Simular latencia

        var responsePayload = new { codigo = "51", mensaje = "Fondos insuficientes" };
        var fechaResponse = DateTime.UtcNow;

        var eventoApiExterna = new ApiExternaEvento
        {
            NombreApiExterna = "ServicioBancario",
            UrlRequest = "https://api.banco-ejemplo.com/transferencias",
            MetodoHttp = "POST",
            PayloadRequest = JsonSerializer.Serialize(requestPayload),
            PayloadResponse = JsonSerializer.Serialize(responsePayload),
            ResultadoHttp = 400,
            FechaHoraRequest = fechaRequest,
            FechaHoraResponse = fechaResponse,
            Exito = false
        };

        await _auditoria.RegistrarEventoAsync(eventoApiExterna);

        _loggerEventGrid.Warning("Llamada a API externa fallida", new Dictionary<string, string>
        {
            { "ApiExterna", "ServicioBancario" },
            { "CodigoError", "51" },
            { "Mensaje", "Fondos insuficientes" }
        });

        return Ok(new
        {
            mensaje = "Ejemplo de API externa fallida ejecutado",
            tiempoRespuestaMs = eventoApiExterna.TiempoRespuestaMs,
            exito = false,
            auditoriaRegistrada = true
        });
    }

    #endregion
}
