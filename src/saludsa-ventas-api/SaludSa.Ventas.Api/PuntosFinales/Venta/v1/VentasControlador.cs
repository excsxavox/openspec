using System.Linq;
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
/// Controlador para operaciones de consulta de ventas
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string MensajeErrorAutorizacion = "Error de autorización";
    private const string ContentTypeExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string NombreArchivoExcel = "ventas_exportacion.xlsx";

    private readonly ILoggerPort _loggerEventGrid;
    private readonly ConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;
    private readonly IExportarVentasExcelServicio _exportarVentasExcelServicio;
    private readonly ObtenerVentaCompletaPorIdCasoDeUso _obtenerVentaCompletaPorIdCasoDeUso;

    public VentasControlador(
        ILoggerPort loggerEventGrid,
        ConsultarVentasConClienteCasoDeUso consultarVentasConClienteCasoDeUso,
        IExportarVentasExcelServicio exportarVentasExcelServicio,
        ObtenerVentaCompletaPorIdCasoDeUso obtenerVentaCompletaPorIdCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarVentasConClienteCasoDeUso = consultarVentasConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasConClienteCasoDeUso));
        _exportarVentasExcelServicio = exportarVentasExcelServicio ?? throw new ArgumentNullException(nameof(exportarVentasExcelServicio));
        _obtenerVentaCompletaPorIdCasoDeUso = obtenerVentaCompletaPorIdCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerVentaCompletaPorIdCasoDeUso));
    }

    /// <summary>
    /// Consulta una lista de ventas con información de clientes y filtros opcionales
    /// </summary>
    /// <param name="idCatEstado">Filtro opcional por estado de la venta</param>
    /// <param name="fechaVentaDesde">Filtro opcional por fecha de venta desde (inclusive)</param>
    /// <param name="fechaVentaHasta">Filtro opcional por fecha de venta hasta (inclusive)</param>
    /// <param name="pagina">Número de página para paginación (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página para paginación (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas con información de clientes que coinciden con los filtros</returns>
    [HttpGet("ventas")]
    [ProducesResponseType(typeof(RespuestaApi<RespuestaConsultaRepositorio<VentaConClienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarVentas(
        [FromQuery] string? idCatEstado = null,
        [FromQuery] DateTime? fechaVentaDesde = null,
        [FromQuery] DateTime? fechaVentaHasta = null,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = ConstruirConsultarVentasRequest(
                idCatEstado: idCatEstado,
                fechaVentaDesde: fechaVentaDesde,
                fechaVentaHasta: fechaVentaHasta);

            var idCompania = User.ObtenerIdCompania();

            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(resultado, "Ventas consultadas exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al consultar ventas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar ventas");
        }
    }

    /// <summary>
    /// Obtiene una venta completa por ID con todas sus relaciones
    /// Incluye información de la venta, documentos, inmuebles, titular y métodos de pago
    /// </summary>
    /// <param name="idVenta">ID de la venta a consultar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Venta completa con todas sus relaciones</returns>
    [HttpGet("ventas/{idVenta}")]
    [ProducesResponseType(typeof(RespuestaApi<VentaCompletaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerVentaCompletaPorId(
        [FromRoute] Guid idVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerVentaCompletaPorIdCasoDeUso.EjecutarAsync(
                idVenta,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Venta no encontrada", resultado.Errores);
                }
                return this.BadRequest("Error al obtener la venta", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Venta obtenida exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al obtener venta completa", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener venta completa por ID", ex,
                new Dictionary<string, string> 
                { 
                    { ClaveLogMensaje, ex.Message },
                    { "IdVenta", idVenta.ToString() }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener venta completa por ID");
        }
    }

    /// <summary>
    /// Exporta las ventas filtradas a un archivo Excel
    /// Utiliza los mismos filtros que el endpoint de consulta para mantener consistencia
    /// </summary>
    /// <param name="idCatEstado">Filtro opcional por estado de la venta</param>
    /// <param name="fechaVentaDesde">Filtro opcional por fecha de venta desde (inclusive)</param>
    /// <param name="fechaVentaHasta">Filtro opcional por fecha de venta hasta (inclusive)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Archivo Excel con las ventas filtradas</returns>
    [HttpGet("ventas/exportar")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarVentasExcel(
        [FromQuery] string? idCatEstado = null,
        [FromQuery] DateTime? fechaVentaDesde = null,
        [FromQuery] DateTime? fechaVentaHasta = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = ConstruirConsultarVentasRequest(
                idCatEstado: idCatEstado,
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
                return BadRequest(new { esExitoso = false, mensaje = "No hay ventas para exportar con los filtros aplicados" });
            }

            // Generar Excel
            var excelStream = await _exportarVentasExcelServicio.GenerarExcelAsync(ventas, cancellationToken);

            var nombreArchivo = $"ventas_exportacion_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";

            return File(excelStream, ContentTypeExcel, nombreArchivo);
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al exportar ventas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al exportar ventas a Excel", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al exportar ventas a Excel");
        }
    }

    /// <summary>
    /// Construye el request de consulta de ventas desde los parámetros del query string
    /// Unifica la lógica para que ambos endpoints (consulta y exportación) usen los mismos filtros
    /// </summary>
    private static ConsultarVentasRequest ConstruirConsultarVentasRequest(
        string? idCatEstado = null,
        DateTime? fechaVentaDesde = null,
        DateTime? fechaVentaHasta = null)
    {
        return new ConsultarVentasRequest(
            IdCatEstado: idCatEstado,
            FechaVentaDesde: fechaVentaDesde,
            FechaVentaHasta: fechaVentaHasta);
    }
}
