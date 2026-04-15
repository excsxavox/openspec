using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Exportación Excel ejecutiva de incentivos por ventas: combina en un libro la data de <c>consultar</c> y <c>consultar-total</c> de Ventas (vía gRPC).
/// </summary>
[Authorize]
[ApiController]
[Route("api/reportes/v1/incentivos-por-ventas")]
public sealed class IncentivosPorVentasExportacionControlador : ControllerBase
{
    private readonly IVentasIncentivosReporteGrpcClient _clienteVentas;
    private readonly ExportarIncentivosPorVentasConsultaYTotalDesdeVentasServicio _exportarExcel;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el controlador de exportación.
    /// </summary>
    /// <param name="clienteVentas">Cliente gRPC hacia Ventas.</param>
    /// <param name="exportarExcel">Servicio que arma el Excel.</param>
    /// <param name="loggerEventGrid">Logger.</param>
    public IncentivosPorVentasExportacionControlador(
        IVentasIncentivosReporteGrpcClient clienteVentas,
        ExportarIncentivosPorVentasConsultaYTotalDesdeVentasServicio exportarExcel,
        ILoggerPort loggerEventGrid)
    {
        _clienteVentas = clienteVentas ?? throw new ArgumentNullException(nameof(clienteVentas));
        _exportarExcel = exportarExcel ?? throw new ArgumentNullException(nameof(exportarExcel));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Exporta a Excel (dos hojas) la información de <c>POST /api/ventas/v1/incentivos-por-ventas/consultar</c> y <c>.../consultar-total</c>.
    /// Cuerpo: mismo JSON que la ruta <c>consultar</c> en Ventas (sin paginación; se ignora si viene paginación).
    /// </summary>
    /// <param name="body">Filtros de consulta en JSON.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Archivo <c>.xlsx</c>.</returns>
    [HttpPost("exportar/excel")]
    [Consumes("application/json")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarExcel(
        [FromBody] JsonElement? body,
        CancellationToken cancellationToken = default)
    {
        var solicitudJson = IncentivosExportacionControladorHelper.NormalizarSolicitudJson(body);

        try
        {
            var metadata = IncentivosExportacionControladorHelper.CrearMetadataAutorizacion(Request);
            var datos = await _clienteVentas
                .ObtenerDatosExportacionIncentivosPorVentasConsultaYTotalAsync(solicitudJson, metadata, cancellationToken)
                .ConfigureAwait(false);

            var (fechaDesde, fechaHasta) = IncentivosExportacionControladorHelper.ParsearRangoFechasDesdeIso(
                datos.FechaDesdeIso,
                datos.FechaHastaIso);

            var sponsorId = IncentivosExportacionControladorHelper.NormalizarSponsorId(datos.SponsorId);
            var bytes = await _exportarExcel
                .ExportarAsync(
                    datos.DatosConsultarJson,
                    datos.DatosTotalJson,
                    datos.FiltrosJson,
                    fechaDesde,
                    fechaHasta,
                    sponsorId,
                    cancellationToken)
                .ConfigureAwait(false);

            var nombreArchivo = $"IncentivosPorVentas_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";
            return File(bytes, IncentivosExportacionControladorHelper.ContentTypeExcel, nombreArchivo);
        }
        catch (ErrorOperacionException ex)
        {
            return IncentivosExportacionControladorHelper.ResolverExportacionError(
                this,
                _loggerEventGrid,
                ex,
                "Error al exportar incentivos por ventas");
        }
    }
}
