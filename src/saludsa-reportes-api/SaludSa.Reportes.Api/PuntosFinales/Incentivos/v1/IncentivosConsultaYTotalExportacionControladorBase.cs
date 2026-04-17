using System.Text.Json;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Base para exportación Excel «consultar + consultar-total» vía gRPC a Ventas (misma forma en puntos y ventas).
/// </summary>
/// <typeparam name="TServicioExcel">Servicio de infraestructura que implementa <see cref="IExportadorExcelIncentivosConsultaYTotal"/>.</typeparam>
[Authorize]
[ApiController]
public abstract class IncentivosConsultaYTotalExportacionControladorBase<TServicioExcel> : ControllerBase
    where TServicioExcel : class, IExportadorExcelIncentivosConsultaYTotal
{
    /// <summary>Cliente gRPC hacia Ventas.</summary>
    protected readonly IVentasIncentivosReporteGrpcClient ClienteVentas;

    /// <summary>Servicio que materializa el libro Excel.</summary>
    protected readonly TServicioExcel ServicioExcel;

    /// <summary>Logger para errores de exportación.</summary>
    protected readonly ILoggerPort LoggerEventGrid;

    private readonly ExportacionExcelConsultaYTotalOpciones _opcionesExportacion;

    /// <summary>
    /// Inicializa dependencias comunes de exportación.
    /// </summary>
    /// <param name="clienteVentas">Cliente gRPC.</param>
    /// <param name="servicioExcel">Servicio de exportación.</param>
    /// <param name="loggerEventGrid">Logger.</param>
    /// <param name="opcionesExportacion">Prefijo de archivo y mensaje de error de log.</param>
    protected IncentivosConsultaYTotalExportacionControladorBase(
        IVentasIncentivosReporteGrpcClient clienteVentas,
        TServicioExcel servicioExcel,
        ILoggerPort loggerEventGrid,
        ExportacionExcelConsultaYTotalOpciones opcionesExportacion)
    {
        ClienteVentas = clienteVentas ?? throw new ArgumentNullException(nameof(clienteVentas));
        ServicioExcel = servicioExcel ?? throw new ArgumentNullException(nameof(servicioExcel));
        LoggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _opcionesExportacion = opcionesExportacion;
    }

    /// <summary>
    /// Exporta a Excel (dos hojas) usando los datos de <c>consultar</c> y <c>consultar-total</c> obtenidos en Ventas vía gRPC.
    /// </summary>
    /// <param name="body">Filtros de consulta en JSON (mismo cuerpo que la API de Ventas).</param>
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
            (metadata, ct) => ConstruirBundleDesdeVentasAsync(solicitudJson, metadata, ct),
            ServicioExcel.ExportarAsync,
            _opcionesExportacion,
            cancellationToken);
    }

    /// <summary>
    /// Obtiene el bundle serializado desde Ventas (RPC específico por tipo de reporte).
    /// </summary>
    /// <param name="solicitudConsultaJson">Cuerpo JSON de la consulta.</param>
    /// <param name="metadata">Metadatos gRPC (p. ej. autorización).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    protected abstract Task<ExportacionIncentivosConsultaYTotalBundle> ConstruirBundleDesdeVentasAsync(
            string solicitudConsultaJson,
            Metadata? metadata,
            CancellationToken cancellationToken);
}
