using System.Globalization;
using System.Text.Json;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Exportación Excel ejecutiva de incentivos por puntos: combina en un libro la data de <c>consultar</c> y <c>consultar-total</c> de Ventas (vía gRPC).
/// </summary>
[Authorize]
[ApiController]
[Route("api/reportes/v1/incentivos-por-puntos")]
public sealed class IncentivosPorPuntosExportacionControlador : ControllerBase
{
    private const string ContentTypeExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IVentasIncentivosReporteGrpcClient _clienteVentas;
    private readonly ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio _exportarExcel;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el controlador de exportación.
    /// </summary>
    /// <param name="clienteVentas">Cliente gRPC hacia Ventas.</param>
    /// <param name="exportarExcel">Servicio que arma el Excel.</param>
    /// <param name="loggerEventGrid">Logger.</param>
    public IncentivosPorPuntosExportacionControlador(
        IVentasIncentivosReporteGrpcClient clienteVentas,
        ExportarIncentivosPorPuntosConsultaYTotalDesdeVentasServicio exportarExcel,
        ILoggerPort loggerEventGrid)
    {
        _clienteVentas = clienteVentas ?? throw new ArgumentNullException(nameof(clienteVentas));
        _exportarExcel = exportarExcel ?? throw new ArgumentNullException(nameof(exportarExcel));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
    public async Task<IActionResult> ExportarExcel(
        [FromBody] JsonElement? body,
        CancellationToken cancellationToken = default)
    {
        var solicitudJson = body is { ValueKind: not JsonValueKind.Undefined and not JsonValueKind.Null }
            ? body.Value.GetRawText()
            : "{}";

        try
        {
            var metadata = CrearMetadataAutorizacion(Request);
            var datos = await _clienteVentas
                .ObtenerDatosExportacionIncentivosPorPuntosConsultaYTotalAsync(solicitudJson, metadata, cancellationToken)
                .ConfigureAwait(false);

            DateTime? fechaDesde = null;
            DateTime? fechaHasta = null;
            if (!string.IsNullOrWhiteSpace(datos.FechaDesdeIso)
                && DateTime.TryParse(datos.FechaDesdeIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fd))
            {
                fechaDesde = fd;
            }

            if (!string.IsNullOrWhiteSpace(datos.FechaHastaIso)
                && DateTime.TryParse(datos.FechaHastaIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fh))
            {
                fechaHasta = fh;
            }

            var sponsorId = string.IsNullOrWhiteSpace(datos.SponsorId) ? null : datos.SponsorId;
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

            var nombreArchivo = $"IncentivosPorPuntos_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";
            return File(bytes, ContentTypeExcel, nombreArchivo);
        }
        catch (ErrorOperacionException ex) when (ex.InnerException is RpcException rex)
        {
            return MapearRpcAAccion(rex);
        }
        catch (ErrorOperacionException ex)
        {
            _loggerEventGrid.Error("Error al exportar incentivos por puntos", ex);
            return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }

    private static Metadata? CrearMetadataAutorizacion(HttpRequest request)
    {
        var auth = request.Headers.Authorization.ToString();
        return string.IsNullOrWhiteSpace(auth)
            ? null
            : new Metadata { { "Authorization", auth } };
    }

    private IActionResult MapearRpcAAccion(RpcException rex)
    {
        return rex.StatusCode switch
        {
            global::Grpc.Core.StatusCode.InvalidArgument => BadRequest(rex.Status.Detail),
            global::Grpc.Core.StatusCode.PermissionDenied => Forbid(),
            global::Grpc.Core.StatusCode.Unauthenticated => Unauthorized(),
            _ => StatusCode(StatusCodes.Status502BadGateway, rex.Status.Detail)
        };
    }
}
