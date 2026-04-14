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
/// Exportación Excel del flujo ejecutivo de incentivos por agencia. Obtiene datos vía gRPC en Ventas y genera el libro en Reportes.
/// </summary>
[Authorize]
[ApiController]
[Route("api/reportes/v1/incentivos-por-agencia")]
public class IncentivosPorAgenciaExportacionControlador : ControllerBase
{
    private const string ContentTypeExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IVentasIncentivosReporteGrpcClient _clienteVentas;
    private readonly ExportarIncentivosPorAgenciaFlujoEjecutivoDesdeVentasServicio _exportarExcel;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el controlador de exportación.
    /// </summary>
    /// <param name="clienteVentas">Cliente gRPC hacia Ventas (datos de negocio).</param>
    /// <param name="exportarExcel">Servicio que arma el Excel en Reportes.</param>
    /// <param name="loggerEventGrid">Logger.</param>
    public IncentivosPorAgenciaExportacionControlador(
        IVentasIncentivosReporteGrpcClient clienteVentas,
        ExportarIncentivosPorAgenciaFlujoEjecutivoDesdeVentasServicio exportarExcel,
        ILoggerPort loggerEventGrid)
    {
        _clienteVentas = clienteVentas ?? throw new ArgumentNullException(nameof(clienteVentas));
        _exportarExcel = exportarExcel ?? throw new ArgumentNullException(nameof(exportarExcel));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Exporta a Excel el resumen mensual y la tabla de ventas por agencia del flujo ejecutivo.
    /// Cuerpo: mismo JSON que <c>POST /api/ventas/v1/incentivos-por-agencia/consultar</c> (sin paginación; se ignora si viene).
    /// </summary>
    /// <param name="body">Filtros de consulta en JSON.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Archivo <c>.xlsx</c> con dos hojas.</returns>
    [HttpPost("exportar/flujo-ejecutivo/excel")]
    [Consumes("application/json")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ExportarFlujoEjecutivoExcel(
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
                .ObtenerDatosExportacionIncentivosPorAgenciaFlujoEjecutivoAsync(solicitudJson, metadata, cancellationToken)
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
                    datos.DatosJson,
                    datos.FiltrosJson,
                    fechaDesde,
                    fechaHasta,
                    sponsorId,
                    cancellationToken)
                .ConfigureAwait(false);

            var nombreArchivo = $"IncentivosPorAgencia_FlujoEjecutivo_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";
            return File(bytes, ContentTypeExcel, nombreArchivo);
        }
        catch (ErrorOperacionException ex) when (ex.InnerException is RpcException rex)
        {
            return MapearRpcAAccion(rex);
        }
        catch (ErrorOperacionException ex)
        {
            _loggerEventGrid.Error("Error al exportar incentivos por agencia (flujo ejecutivo)", ex);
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
