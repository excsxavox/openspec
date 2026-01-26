using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar ventas realizadas (completadas)
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasRealizadasControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string MensajeErrorAutorizacion = "Error de autorización";
    private const string ContentTypeExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private static readonly string EstadoCompletado = "COMPLETADO";

    private readonly ILoggerPort _loggerEventGrid;
    private readonly ConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;
    private readonly IExportarVentasExcelServicio _exportarVentasExcelServicio;

    public VentasRealizadasControlador(
        ILoggerPort loggerEventGrid,
        ConsultarVentasConClienteCasoDeUso consultarVentasConClienteCasoDeUso,
        IExportarVentasExcelServicio exportarVentasExcelServicio)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarVentasConClienteCasoDeUso = consultarVentasConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasConClienteCasoDeUso));
        _exportarVentasExcelServicio = exportarVentasExcelServicio ?? throw new ArgumentNullException(nameof(exportarVentasExcelServicio));
    }

    /// <summary>
    /// Consulta una lista de ventas realizadas (completadas) con información de clientes y filtros opcionales
    /// </summary>
    /// <param name="fechaVentaDesde">Filtro opcional por fecha de venta desde (inclusive)</param>
    /// <param name="fechaVentaHasta">Filtro opcional por fecha de venta hasta (inclusive)</param>
    /// <param name="pagina">Número de página para paginación (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página para paginación (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas realizadas con información de clientes que coinciden con los filtros</returns>
    [HttpGet("realizadas")]
    [ProducesResponseType(typeof(RespuestaApi<RespuestaConsultaRepositorio<VentaConClienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarRealizadas(
        [FromQuery] DateTime? fechaVentaDesde = null,
        [FromQuery] DateTime? fechaVentaHasta = null,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = ConstruirConsultarVentasRequest(
                fechaVentaDesde: fechaVentaDesde,
                fechaVentaHasta: fechaVentaHasta);

            var idCompania = User.ObtenerIdCompania();

            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(resultado, "Ventas realizadas consultadas exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al consultar ventas realizadas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas realizadas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar ventas realizadas");
        }
    }

    /// <summary>
    /// Exporta las ventas realizadas filtradas a un archivo Excel
    /// Utiliza los mismos filtros que el endpoint de consulta para mantener consistencia
    /// </summary>
    /// <param name="fechaVentaDesde">Filtro opcional por fecha de venta desde (inclusive)</param>
    /// <param name="fechaVentaHasta">Filtro opcional por fecha de venta hasta (inclusive)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con las ventas realizadas filtradas</returns>
    [HttpGet("realizadas/exportar")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarVentasRealizadasExcel(
        [FromQuery] DateTime? fechaVentaDesde = null,
        [FromQuery] DateTime? fechaVentaHasta = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = ConstruirConsultarVentasRequest(
                fechaVentaDesde: fechaVentaDesde,
                fechaVentaHasta: fechaVentaHasta);

            var idCompania = User.ObtenerIdCompania();

            // Obtener todas las ventas sin paginación para la exportación
            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                pagina: null, // Sin paginación para exportar todo
                tamanoPagina: null,
                cancellationToken);

            var ventas = resultado.Datos ?? new List<VentaConClienteDto>();

            if (ventas.Count == 0)
            {
                return BadRequest(new { esExitoso = false, mensaje = "No hay ventas realizadas para exportar con los filtros aplicados" });
            }

            // Generar Excel
            var excelStream = await _exportarVentasExcelServicio.GenerarExcelAsync(ventas, cancellationToken);

            var nombreArchivo = $"ventas_realizadas_exportacion_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";

            return File(excelStream, ContentTypeExcel, nombreArchivo);
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al exportar ventas realizadas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar ventas realizadas a Excel", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar ventas realizadas a Excel");
        }
    }

    /// <summary>
    /// Construye el request de consulta de ventas realizadas desde los parámetros del query string
    /// Siempre filtra por estado COMPLETADO
    /// </summary>
    private static ConsultarVentasRequest ConstruirConsultarVentasRequest(
        DateTime? fechaVentaDesde = null,
        DateTime? fechaVentaHasta = null)
    {
        return new ConsultarVentasRequest(
            IdCatEstado: EstadoCompletado, // Siempre filtrar por estado COMPLETADO
            FechaVentaDesde: fechaVentaDesde,
            FechaVentaHasta: fechaVentaHasta);
    }
}
