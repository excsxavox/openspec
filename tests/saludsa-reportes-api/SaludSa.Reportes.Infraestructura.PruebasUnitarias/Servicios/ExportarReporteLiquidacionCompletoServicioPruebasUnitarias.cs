using System.Text.Json;
using Moq;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ExportarReporteLiquidacionCompletoServicio"/>.
/// </summary>
public class ExportarReporteLiquidacionCompletoServicioPruebasUnitarias
{
    private static ExportarReporteRequest CrearRequestConFechaAnioMes(string fechaAnioMes)
    {
        var filtros = JsonSerializer.SerializeToElement(new { fechaAnioMes });
        return new ExportarReporteRequest(
            ExportType.Excel,
            "Liquidación Completo",
            "liquidacion-completo.xlsx",
            filtros,
            null,
            null);
    }

    private static ExportarReporteRequest CrearRequestSinFechaAnioMes()
    {
        var filtros = JsonSerializer.SerializeToElement(new { });
        return new ExportarReporteRequest(
            ExportType.Excel,
            "Liquidación Completo",
            "liquidacion-completo.xlsx",
            filtros,
            null,
            null);
    }

    [Fact]
    public void Constructor_ConProviderResumenNull_DeberiaLanzarArgumentNullException()
    {
        var mockMensual = new Mock<IReporteDataProvider<ReporteLiquidacionMensualProductoExportarRequest, ReporteLiquidacionMensualProductoItemDto>>();
        var mockDistribucion = new Mock<IReporteDataProvider<ReporteLiquidacionDistribucionPrimasExportarRequest, ReporteLiquidacionDistribucionPrimasItemDto>>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportarReporteLiquidacionCompletoServicio(
                null!,
                mockMensual.Object,
                mockDistribucion.Object));

        Assert.Equal("providerResumen", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConProviderMensualProductoNull_DeberiaLanzarArgumentNullException()
    {
        var mockResumen = new Mock<IReporteDataProvider<ReporteLiquidacionResumenExportarRequest, ReporteLiquidacionResumenItemDto>>();
        var mockDistribucion = new Mock<IReporteDataProvider<ReporteLiquidacionDistribucionPrimasExportarRequest, ReporteLiquidacionDistribucionPrimasItemDto>>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportarReporteLiquidacionCompletoServicio(
                mockResumen.Object,
                null!,
                mockDistribucion.Object));

        Assert.Equal("providerMensualProducto", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConProviderDistribucionPrimasNull_DeberiaLanzarArgumentNullException()
    {
        var mockResumen = new Mock<IReporteDataProvider<ReporteLiquidacionResumenExportarRequest, ReporteLiquidacionResumenItemDto>>();
        var mockMensual = new Mock<IReporteDataProvider<ReporteLiquidacionMensualProductoExportarRequest, ReporteLiquidacionMensualProductoItemDto>>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportarReporteLiquidacionCompletoServicio(
                mockResumen.Object,
                mockMensual.Object,
                null!));

        Assert.Equal("providerDistribucionPrimas", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var mockResumen = new Mock<IReporteDataProvider<ReporteLiquidacionResumenExportarRequest, ReporteLiquidacionResumenItemDto>>();
        var mockMensual = new Mock<IReporteDataProvider<ReporteLiquidacionMensualProductoExportarRequest, ReporteLiquidacionMensualProductoItemDto>>();
        var mockDistribucion = new Mock<IReporteDataProvider<ReporteLiquidacionDistribucionPrimasExportarRequest, ReporteLiquidacionDistribucionPrimasItemDto>>();

        var servicio = new ExportarReporteLiquidacionCompletoServicio(
            mockResumen.Object,
            mockMensual.Object,
            mockDistribucion.Object);

        Assert.NotNull(servicio);
    }

    [Fact]
    public async Task ExportarAsync_ConRequestSinFechaAnioMes_DeberiaLanzarArgumentException()
    {
        var mockResumen = new Mock<IReporteDataProvider<ReporteLiquidacionResumenExportarRequest, ReporteLiquidacionResumenItemDto>>();
        var mockMensual = new Mock<IReporteDataProvider<ReporteLiquidacionMensualProductoExportarRequest, ReporteLiquidacionMensualProductoItemDto>>();
        var mockDistribucion = new Mock<IReporteDataProvider<ReporteLiquidacionDistribucionPrimasExportarRequest, ReporteLiquidacionDistribucionPrimasItemDto>>();

        var servicio = new ExportarReporteLiquidacionCompletoServicio(
            mockResumen.Object,
            mockMensual.Object,
            mockDistribucion.Object);

        var request = CrearRequestSinFechaAnioMes();

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            servicio.ExportarAsync(request, CancellationToken.None));

        Assert.Equal("request", ex.ParamName);
        Assert.Contains("fechaAnioMes", ex.Message);
        mockResumen.Verify(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionResumenExportarRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExportarAsync_ConRequestConFechaAnioMes_DeberiaInvocarLosTresProveedoresYDevolverArchivoYTotal()
    {
        var fechaAnioMes = "2024-01";
        var datosResumen = new List<ReporteLiquidacionResumenItemDto> { new() { FechaAnioMes = fechaAnioMes, Sponsor = "S1" } };
        var datosMensual = new List<ReporteLiquidacionMensualProductoItemDto> { new() { FechaAnioMes = fechaAnioMes, MontoTotal = 100m } };
        var datosDistribucion = new List<ReporteLiquidacionDistribucionPrimasItemDto> { new() { FechaAnioMes = fechaAnioMes, MontoTotal = 50m } };

        var mockResumen = new Mock<IReporteDataProvider<ReporteLiquidacionResumenExportarRequest, ReporteLiquidacionResumenItemDto>>();
        mockResumen
            .Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionResumenExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosResumen);

        var mockMensual = new Mock<IReporteDataProvider<ReporteLiquidacionMensualProductoExportarRequest, ReporteLiquidacionMensualProductoItemDto>>();
        mockMensual
            .Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionMensualProductoExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosMensual);

        var mockDistribucion = new Mock<IReporteDataProvider<ReporteLiquidacionDistribucionPrimasExportarRequest, ReporteLiquidacionDistribucionPrimasItemDto>>();
        mockDistribucion
            .Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionDistribucionPrimasExportarRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosDistribucion);

        var servicio = new ExportarReporteLiquidacionCompletoServicio(
            mockResumen.Object,
            mockMensual.Object,
            mockDistribucion.Object);

        var request = CrearRequestConFechaAnioMes(fechaAnioMes);

        var (archivoBytes, totalRegistros) = await servicio.ExportarAsync(request, CancellationToken.None);

        Assert.NotNull(archivoBytes);
        Assert.True(archivoBytes.Length > 0);
        Assert.True(archivoBytes[0] == 0x50 && archivoBytes[1] == 0x4B);
        Assert.Equal(3, totalRegistros);

        mockResumen.Verify(p => p.ObtenerDatosAsync(
            It.Is<ReporteLiquidacionResumenExportarRequest>(r => r.FechaAnioMes == fechaAnioMes),
            It.IsAny<CancellationToken>()), Times.Once);
        mockMensual.Verify(p => p.ObtenerDatosAsync(
            It.Is<ReporteLiquidacionMensualProductoExportarRequest>(r => r.FechaAnioMes == fechaAnioMes),
            It.IsAny<CancellationToken>()), Times.Once);
        mockDistribucion.Verify(p => p.ObtenerDatosAsync(
            It.Is<ReporteLiquidacionDistribucionPrimasExportarRequest>(r => r.FechaAnioMes == fechaAnioMes),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportarAsync_ConListasVacias_DeberiaDevolverTotalRegistrosCero()
    {
        var fechaAnioMes = "2024-02";
        var mockResumen = new Mock<IReporteDataProvider<ReporteLiquidacionResumenExportarRequest, ReporteLiquidacionResumenItemDto>>();
        mockResumen.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionResumenExportarRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<ReporteLiquidacionResumenItemDto>());

        var mockMensual = new Mock<IReporteDataProvider<ReporteLiquidacionMensualProductoExportarRequest, ReporteLiquidacionMensualProductoItemDto>>();
        mockMensual.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionMensualProductoExportarRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<ReporteLiquidacionMensualProductoItemDto>());

        var mockDistribucion = new Mock<IReporteDataProvider<ReporteLiquidacionDistribucionPrimasExportarRequest, ReporteLiquidacionDistribucionPrimasItemDto>>();
        mockDistribucion.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionDistribucionPrimasExportarRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<ReporteLiquidacionDistribucionPrimasItemDto>());

        var servicio = new ExportarReporteLiquidacionCompletoServicio(
            mockResumen.Object,
            mockMensual.Object,
            mockDistribucion.Object);

        var request = CrearRequestConFechaAnioMes(fechaAnioMes);

        var (archivoBytes, totalRegistros) = await servicio.ExportarAsync(request, CancellationToken.None);

        Assert.NotNull(archivoBytes);
        Assert.True(archivoBytes.Length > 0);
        Assert.Equal(0, totalRegistros);
    }

    [Fact]
    public async Task ExportarAsync_ConLogger_DeberiaInvocarInfoConDiccionario()
    {
        var fechaAnioMes = "2024-03";
        var datosResumen = new List<ReporteLiquidacionResumenItemDto> { new() { FechaAnioMes = fechaAnioMes } };
        var datosMensual = new List<ReporteLiquidacionMensualProductoItemDto>(new ReporteLiquidacionMensualProductoItemDto[] { new() });
        var datosDistribucion = new List<ReporteLiquidacionDistribucionPrimasItemDto>(new ReporteLiquidacionDistribucionPrimasItemDto[] { new(), new() });

        var mockResumen = new Mock<IReporteDataProvider<ReporteLiquidacionResumenExportarRequest, ReporteLiquidacionResumenItemDto>>();
        mockResumen.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionResumenExportarRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(datosResumen);

        var mockMensual = new Mock<IReporteDataProvider<ReporteLiquidacionMensualProductoExportarRequest, ReporteLiquidacionMensualProductoItemDto>>();
        mockMensual.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionMensualProductoExportarRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(datosMensual);

        var mockDistribucion = new Mock<IReporteDataProvider<ReporteLiquidacionDistribucionPrimasExportarRequest, ReporteLiquidacionDistribucionPrimasItemDto>>();
        mockDistribucion.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionDistribucionPrimasExportarRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(datosDistribucion);

        var mockLogger = new Mock<ILoggerPort>();

        var servicio = new ExportarReporteLiquidacionCompletoServicio(
            mockResumen.Object,
            mockMensual.Object,
            mockDistribucion.Object,
            mockLogger.Object);

        var request = CrearRequestConFechaAnioMes(fechaAnioMes);

        await servicio.ExportarAsync(request, CancellationToken.None);

        mockLogger.Verify(
            l => l.Info(
                "Exportación reporte liquidación completo completada",
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("FechaAnioMes") && d["FechaAnioMes"] == fechaAnioMes &&
                    d.ContainsKey("TotalRegistros") && d["TotalRegistros"] == "4" &&
                    d.ContainsKey("Resumen") && d["Resumen"] == "1" &&
                    d.ContainsKey("MensualProducto") && d["MensualProducto"] == "1" &&
                    d.ContainsKey("DistribucionPrimas") && d["DistribucionPrimas"] == "2")),
            Times.Once);
    }

    [Fact]
    public async Task ExportarAsync_ConCancellationToken_DeberiaPasarloALosProveedores()
    {
        var fechaAnioMes = "2024-04";
        var cts = new CancellationTokenSource();
        var token = cts.Token;

        var mockResumen = new Mock<IReporteDataProvider<ReporteLiquidacionResumenExportarRequest, ReporteLiquidacionResumenItemDto>>();
        mockResumen.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionResumenExportarRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<ReporteLiquidacionResumenItemDto>());

        var mockMensual = new Mock<IReporteDataProvider<ReporteLiquidacionMensualProductoExportarRequest, ReporteLiquidacionMensualProductoItemDto>>();
        mockMensual.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionMensualProductoExportarRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<ReporteLiquidacionMensualProductoItemDto>());

        var mockDistribucion = new Mock<IReporteDataProvider<ReporteLiquidacionDistribucionPrimasExportarRequest, ReporteLiquidacionDistribucionPrimasItemDto>>();
        mockDistribucion.Setup(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionDistribucionPrimasExportarRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<ReporteLiquidacionDistribucionPrimasItemDto>());

        var servicio = new ExportarReporteLiquidacionCompletoServicio(
            mockResumen.Object,
            mockMensual.Object,
            mockDistribucion.Object);

        var request = CrearRequestConFechaAnioMes(fechaAnioMes);

        await servicio.ExportarAsync(request, token);

        mockResumen.Verify(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionResumenExportarRequest>(), token), Times.Once);
        mockMensual.Verify(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionMensualProductoExportarRequest>(), token), Times.Once);
        mockDistribucion.Verify(p => p.ObtenerDatosAsync(It.IsAny<ReporteLiquidacionDistribucionPrimasExportarRequest>(), token), Times.Once);
    }
}
