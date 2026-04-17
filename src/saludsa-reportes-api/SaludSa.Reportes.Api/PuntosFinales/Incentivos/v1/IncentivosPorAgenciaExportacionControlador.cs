using System.Text.Json;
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
        var solicitudJson = IncentivosExportacionControladorHelper.NormalizarSolicitudJson(body);

        try
        {
            var metadata = IncentivosExportacionControladorHelper.CrearMetadataAutorizacion(Request);
            var datos = await _clienteVentas
                .ObtenerDatosExportacionIncentivosPorAgenciaFlujoEjecutivoAsync(solicitudJson, metadata, cancellationToken)
                .ConfigureAwait(false);

            var (fechaDesde, fechaHasta) = IncentivosExportacionControladorHelper.ParsearRangoFechasDesdeIso(
                datos.FechaDesdeIso,
                datos.FechaHastaIso);

            var sponsorId = IncentivosExportacionControladorHelper.NormalizarSponsorId(datos.SponsorId);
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
            return File(bytes, IncentivosExportacionControladorHelper.ContentTypeExcel, nombreArchivo);
        }
        catch (ErrorOperacionException ex)
        {
            return IncentivosExportacionControladorHelper.ResolverExportacionError(
                this,
                _loggerEventGrid,
                ex,
                "Error al exportar incentivos por agencia (flujo ejecutivo)");
        }
    }
}
