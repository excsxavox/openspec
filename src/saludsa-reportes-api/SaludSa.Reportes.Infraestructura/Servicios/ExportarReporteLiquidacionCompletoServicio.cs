using System.Text.Json;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Exportacion.Excel;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación que exporta en un único Excel los tres reportes de liquidación (Resumen, Mensual Producto, Distribución Primas).
/// </summary>
public sealed class ExportarReporteLiquidacionCompletoServicio : IExportarReporteLiquidacionCompletoServicio
{
    private readonly IReporteDataProvider<ReporteLiquidacionResumenExportarRequest, ReporteLiquidacionResumenItemDto> _providerResumen;
    private readonly IReporteDataProvider<ReporteLiquidacionMensualProductoExportarRequest, ReporteLiquidacionMensualProductoItemDto> _providerMensualProducto;
    private readonly IReporteDataProvider<ReporteLiquidacionDistribucionPrimasExportarRequest, ReporteLiquidacionDistribucionPrimasItemDto> _providerDistribucionPrimas;
    private readonly ILoggerPort? _logger;

    /// <summary>
    /// Inicializa el servicio con los tres proveedores de datos de liquidación.
    /// </summary>
    public ExportarReporteLiquidacionCompletoServicio(
        IReporteDataProvider<ReporteLiquidacionResumenExportarRequest, ReporteLiquidacionResumenItemDto> providerResumen,
        IReporteDataProvider<ReporteLiquidacionMensualProductoExportarRequest, ReporteLiquidacionMensualProductoItemDto> providerMensualProducto,
        IReporteDataProvider<ReporteLiquidacionDistribucionPrimasExportarRequest, ReporteLiquidacionDistribucionPrimasItemDto> providerDistribucionPrimas,
        ILoggerPort? logger = null)
    {
        _providerResumen = providerResumen ?? throw new ArgumentNullException(nameof(providerResumen));
        _providerMensualProducto = providerMensualProducto ?? throw new ArgumentNullException(nameof(providerMensualProducto));
        _providerDistribucionPrimas = providerDistribucionPrimas ?? throw new ArgumentNullException(nameof(providerDistribucionPrimas));
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<(byte[] ArchivoBytes, int TotalRegistros)> ExportarAsync(
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        var fechaAnioMes = ExtraerFechaAnioMes(request);
        if (string.IsNullOrWhiteSpace(fechaAnioMes))
        {
            throw new ArgumentException("El período (fechaAnioMes) es obligatorio en filtros y debe estar en formato yyyy-MM.", nameof(request));
        }

        var reqResumen = new ReporteLiquidacionResumenExportarRequest(fechaAnioMes);
        var reqMensualProducto = new ReporteLiquidacionMensualProductoExportarRequest(fechaAnioMes);
        var reqDistribucion = new ReporteLiquidacionDistribucionPrimasExportarRequest(fechaAnioMes);

        var tResumen = _providerResumen.ObtenerDatosAsync(reqResumen, cancellationToken);
        var tMensual = _providerMensualProducto.ObtenerDatosAsync(reqMensualProducto, cancellationToken);
        var tDistribucion = _providerDistribucionPrimas.ObtenerDatosAsync(reqDistribucion, cancellationToken);

        await Task.WhenAll(tResumen, tMensual, tDistribucion).ConfigureAwait(false);

        var datosResumen = await tResumen.ConfigureAwait(false);
        var datosMensual = await tMensual.ConfigureAwait(false);
        var datosDistribucion = await tDistribucion.ConfigureAwait(false);

        var totalRegistros = datosResumen.Count + datosMensual.Count + datosDistribucion.Count;
        var archivoBytes = ReporteLiquidacionCompletoExcelBuilder.Build(datosResumen, datosMensual, datosDistribucion);

        _logger?.Info("Exportación reporte liquidación completo completada",
            new Dictionary<string, string>
            {
                { "FechaAnioMes", fechaAnioMes },
                { "TotalRegistros", totalRegistros.ToString() },
                { "Resumen", datosResumen.Count.ToString() },
                { "MensualProducto", datosMensual.Count.ToString() },
                { "DistribucionPrimas", datosDistribucion.Count.ToString() }
            });

        return (archivoBytes, totalRegistros);
    }

    private static string? ExtraerFechaAnioMes(ExportarReporteRequest request)
    {
        if (request.Filtros.ValueKind != JsonValueKind.Object)
            return null;
        if (request.Filtros.TryGetProperty("fechaAnioMes", out var prop))
            return prop.GetString();
        return null;
    }
}
