using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using CoreVentasRequest = SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.ConsultarVentasRequest;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar ventas realizadas (completadas)
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasRealizadasControlador : VentasControladorBase
{
    private static readonly string EstadoCompletado = "COMPLETADO";

    private readonly ConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;
    private readonly IExportarVentasExcelServicio _exportarVentasExcelServicio;
    private readonly IGenerarNombreArchivoDescargasServicio _generarNombreArchivoDescargasServicio;
    private readonly IServicioCompania _servicioCompania;

    public VentasRealizadasControlador(
        ILoggerPort loggerEventGrid,
        ConsultarVentasConClienteCasoDeUso consultarVentasConClienteCasoDeUso,
        IExportarVentasExcelServicio exportarVentasExcelServicio,
        IGenerarNombreArchivoDescargasServicio generarNombreArchivoDescargasServicio,
        IServicioCompania servicioCompania)
        : base(loggerEventGrid)
    {
        _consultarVentasConClienteCasoDeUso = consultarVentasConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasConClienteCasoDeUso));
        _exportarVentasExcelServicio = exportarVentasExcelServicio ?? throw new ArgumentNullException(nameof(exportarVentasExcelServicio));
        _generarNombreArchivoDescargasServicio = generarNombreArchivoDescargasServicio ?? throw new ArgumentNullException(nameof(generarNombreArchivoDescargasServicio));
        _servicioCompania = servicioCompania ?? throw new ArgumentNullException(nameof(servicioCompania));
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
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "consultar ventas realizadas");
            return ManejarErrorGeneral(ex, "consultar ventas realizadas");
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

            // Obtener todas las ventas sin paginación para la exportación completa
            // Al pasar null en ambos parámetros de paginación, el caso de uso ejecuta ConsultarTodosAsync
            // que retorna todos los registros que coincidan con los filtros aplicados
            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                request,
                idCompania,
                pagina: null,
                tamanoPagina: null,
                cancellationToken);

            var ventas = resultado.Datos ?? new List<VentaConClienteDto>();

            if (ventas.Count == 0)
            {
                return BadRequest(new { esExitoso = false, mensaje = "No hay ventas realizadas para exportar con los filtros aplicados" });
            }

            var filtrosAplicados = ConstruirFiltrosAplicadosExportarRealizadas(fechaVentaDesde, fechaVentaHasta);

            var nombreSponsor = "General";
            if (idCompania.HasValue)
            {
                var resultadoNombre = await _servicioCompania.ObtenerNombreCompaniaAsync(idCompania.Value, cancellationToken);
                if (resultadoNombre.EsExitoso && !string.IsNullOrWhiteSpace(resultadoNombre.Valor))
                {
                    nombreSponsor = resultadoNombre.Valor;
                }
            }

            // Generar Excel con diseño alineado a reportes (colores, autofiltros, filtros aplicados)
            var excelStream = await _exportarVentasExcelServicio.GenerarExcelAsync(
                ventas,
                filtrosAplicados,
                "Reporte Ventas Realizadas",
                nombreSponsor,
                cancellationToken);

            var usuario = User.Identity?.Name ?? "sistema";
            var nombreArchivo = await _generarNombreArchivoDescargasServicio.GenerarNombreArchivoYRegistrarAsync(
                "VentasRealizadas",
                nombreSponsor,
                usuario,
                fechaVentaDesde,
                fechaVentaHasta,
                cancellationToken) ?? $"ventas_realizadas_exportacion_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";

            return File(excelStream, ContentTypeExcel, nombreArchivo);
        }
        catch (Exception ex)
        {
            if (ex is UnauthorizedAccessException uex)
                return ManejarErrorAutorizacion(uex, "exportar ventas realizadas");
            return ManejarErrorGeneral(ex, "exportar ventas realizadas a Excel");
        }
    }

    /// <summary>
    /// Construye el diccionario de filtros aplicados para la sección del Excel (ventas realizadas).
    /// Solo incluye los filtros de la UI: fecha desde y fecha hasta.
    /// </summary>
    private static Dictionary<string, string> ConstruirFiltrosAplicadosExportarRealizadas(
        DateTime? fechaVentaDesde,
        DateTime? fechaVentaHasta)
    {
        var filtros = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (fechaVentaDesde.HasValue)
        {
            filtros["Fecha venta desde"] = fechaVentaDesde.Value.ToString("dd/MM/yyyy");
        }

        if (fechaVentaHasta.HasValue)
        {
            filtros["Fecha venta hasta"] = fechaVentaHasta.Value.ToString("dd/MM/yyyy");
        }

        return filtros;
    }

    /// <summary>
    /// Construye el request de consulta de ventas realizadas desde los parámetros del query string
    /// Siempre filtra por estado COMPLETADO
    /// </summary>
    private static CoreVentasRequest ConstruirConsultarVentasRequest(
        DateTime? fechaVentaDesde = null,
        DateTime? fechaVentaHasta = null)
    {
        return new CoreVentasRequest(
            IdCatEstado: EstadoCompletado, // Siempre filtrar por estado COMPLETADO
            FechaVentaDesde: fechaVentaDesde,
            FechaVentaHasta: fechaVentaHasta);
    }
}
