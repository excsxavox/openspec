using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Exportación Excel ejecutiva de incentivos por puntos: combina en un libro la data de <c>consultar</c> y <c>consultar-total</c> de Ventas (vía gRPC).
/// </summary>
[Authorize]
[ApiController]
[Route("api/reportes/v1/incentivos-por-puntos")]
public sealed class IncentivosPorPuntosExportacionControlador
    : IncentivosConsultaYTotalExportacionControladorBase<ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio>
{
    /// <inheritdoc />
    public IncentivosPorPuntosExportacionControlador(
        IVentasIncentivosReporteGrpcClient clienteVentas,
        ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio exportarExcel,
        ILoggerPort loggerEventGrid)
        : base(clienteVentas, exportarExcel, loggerEventGrid)
    {
    }

    /// <summary>
    /// Exporta a Excel (dos hojas) la información de <c>POST /api/ventas/v1/incentivos-por-puntos/consultar</c> y <c>.../consultar-total</c>.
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
    public Task<IActionResult> ExportarExcel(
        [FromBody] JsonElement? body,
        CancellationToken cancellationToken = default)
    {
        var solicitudJson = IncentivosExportacionControladorHelper.NormalizarSolicitudJson(body);
        return IncentivosExportacionControladorHelper.EjecutarExportacionExcelConsultaYTotalAsync(
            this,
            LoggerEventGrid,
            Request,
            async (metadata, ct) =>
            {
                var d = await ClienteVentas
                    .ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalAsync(solicitudJson, metadata, ct)
                    .ConfigureAwait(false);
                return new IncentivosExportacionControladorHelper.ExportacionIncentivosConsultaYTotalBundle(
                    d.DatosConsultarJson,
                    d.DatosTotalJson,
                    d.FiltrosJson,
                    d.FechaDesdeIso,
                    d.FechaHastaIso,
                    d.SponsorId);
            },
            ServicioExcel.ExportarAsync,
            "IncentivosPorPuntos",
            "Error al exportar incentivos por puntos",
            cancellationToken);
    }
}
