using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Moq;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Aplicacion.Servicios;
using Reportes.Infraestructura.Exportacion.Excel;
using Reportes.Infraestructura.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Reportes.Infraestructura.PruebasUnitarias.Helpers;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ExportarFacturacionDetalleLiquidacionServicio"/>.
/// </summary>
public class ExportarFacturacionDetalleLiquidacionServicioPruebasUnitarias
{
    private static ExportarFacturacionDetalleLiquidacionServicio CrearServicio(
        ReporteCasosDeUsoAgrupados? casosDeUso = null,
        ExcelReporteBuilder? excelBuilder = null,
        IObtenerDatosSponsorParaReporteServicio? obtenerSponsor = null,
        ILoggerPort? logger = null)
    {
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        var builder = excelBuilder ?? new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var mockLogger = logger ?? new Mock<ILoggerPort>().Object;
        var mockSponsor = obtenerSponsor ?? new Mock<IObtenerDatosSponsorParaReporteServicio>().Object;

        var mockGrupos = new Mock<IResolverNombresGruposProductoServicio>();
        mockGrupos
            .Setup(r => r.ResolverNombresGruposProductoAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string? v, CancellationToken _) => v);
        var mockProductos = new Mock<IResolverNombresProductosServicio>();
        mockProductos
            .Setup(r => r.ResolverNombresProductosAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string? v, CancellationToken _) => v);
        var mockPlanes = new Mock<IResolverNombresPlanesServicio>();
        mockPlanes
            .Setup(r => r.ResolverNombresPlanesAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string? v, CancellationToken _) => v);

        return new ExportarFacturacionDetalleLiquidacionServicio(
            casosDeUso ?? ReporteCasosDeUsoAgrupadosFabricaParaPruebasInfraestructura.Crear(),
            builder,
            mockSponsor,
            mockGrupos.Object,
            mockProductos.Object,
            mockPlanes.Object,
            mockLogger);
    }

    private static bool ObtenerEstimacionAlturaFiltrosCabeceraDesdeCampo(ExcelReporteBuilder builder)
    {
        var campo = typeof(ExcelReporteBuilder).GetField("_estimarAlturaFilasFiltrosCabecera",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(campo);
        return (bool)(campo.GetValue(builder) ?? false);
    }

    private static ExportarReporteRequest CrearRequestValido(JsonElement? filtros = null)
    {
        var f = filtros ?? JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["fechaHasta"] = "31/12/2024",
            ["reportePorProducto"] = false
        });
        return new ExportarReporteRequest(ExportType.Excel, "", "", f);
    }

    [Fact]
    public void Constructor_ConCasosDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var mockSponsor = new Mock<IObtenerDatosSponsorParaReporteServicio>();
        var mockGrupos = new Mock<IResolverNombresGruposProductoServicio>();
        var mockProductos = new Mock<IResolverNombresProductosServicio>();
        var mockPlanes = new Mock<IResolverNombresPlanesServicio>();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportarFacturacionDetalleLiquidacionServicio(
                null!,
                builder,
                mockSponsor.Object,
                mockGrupos.Object,
                mockProductos.Object,
                mockPlanes.Object,
                mockLogger.Object));

        Assert.Equal("casosDeUsoAgrupados", ex.ParamName);
    }

    [Fact]
    public async Task ExportarAsync_SinFechaHasta_DeberiaLanzarArgumentException()
    {
        var servicio = CrearServicio();
        var filtros = JsonSerializer.SerializeToElement(new Dictionary<string, object?> { ["fechaHasta"] = "" });
        var request = new ExportarReporteRequest(ExportType.Excel, "", "", filtros);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => servicio.ExportarAsync(request));

        Assert.Contains("fechaHasta", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExportarAsync_ConReportePorProducto_DeberiaLanzarArgumentException()
    {
        var servicio = CrearServicio();
        var filtros = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["fechaHasta"] = "31/12/2024",
            ["reportePorProducto"] = true
        });
        var request = new ExportarReporteRequest(ExportType.Excel, "", "", filtros);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => servicio.ExportarAsync(request));

        Assert.Contains("reportePorProducto", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExportarAsync_ConTodosPorHojaSinPlanes_DeberiaLanzarArgumentException()
    {
        var servicio = CrearServicio();
        var filtros = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["fechaHasta"] = "31/12/2024",
            ["reportePorProducto"] = false,
            ["todosPorHoja"] = true,
            ["planesPorHoja"] = Array.Empty<object>()
        });
        var request = new ExportarReporteRequest(ExportType.Excel, "", "", filtros);

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => servicio.ExportarAsync(request));

        Assert.Contains("todosPorHoja", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExportarAsync_ConFiltrosQueNoDeserializanAlDto_DeberiaLanzarArgumentException()
    {
        var servicio = CrearServicio();
        using var doc = JsonDocument.Parse("[]");
        var request = new ExportarReporteRequest(ExportType.Excel, "", "", doc.RootElement.Clone());

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => servicio.ExportarAsync(request));

        Assert.Equal("request", ex.ParamName);
        Assert.NotNull(ex.InnerException);
    }

    [Fact]
    public async Task ExportarAsync_ConDatosVacios_DeberiaRetornarExcelYTotalCero()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = CrearServicio(logger: mockLogger.Object);
        var request = CrearRequestValido();

        var (bytes, total) = await servicio.ExportarAsync(request);

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 50);
        Assert.Equal(0, total);
        mockLogger.Verify(l => l.Info(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    [Fact]
    public async Task ExportarAsync_ConNombreReportePersonalizado_DeberiaIncluirTituloEnFlujo()
    {
        var servicio = CrearServicio();
        var filtros = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["fechaHasta"] = "31/01/2025",
            ["reportePorProducto"] = false
        });
        var request = new ExportarReporteRequest(ExportType.Excel, "Mi título liquidación", "", filtros);

        var (bytes, _) = await servicio.ExportarAsync(request);

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public async Task ExportarAsync_CuandoSponsorFalla_DeberiaLanzarErrorOperacionException()
    {
        var mockSponsor = new Mock<IObtenerDatosSponsorParaReporteServicio>();
        mockSponsor
            .Setup(s => s.ObtenerNombreYLogoAsync("99", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo blob"));

        var servicio = CrearServicio(obtenerSponsor: mockSponsor.Object);
        var filtros = JsonSerializer.SerializeToElement(new Dictionary<string, object?>
        {
            ["fechaHasta"] = "30/06/2024",
            ["reportePorProducto"] = false,
            ["sponsors"] = new[] { "99" }
        });
        var request = new ExportarReporteRequest(ExportType.Excel, "", "", filtros, "99");

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() => servicio.ExportarAsync(request));

        Assert.NotNull(ex.InnerException);
    }

    /// <summary>
    /// Tras exportar, el <see cref="ExcelReporteBuilder"/> debe dejar la columna de inicio en 2 para no afectar otros usos del mismo scope.
    /// </summary>
    [Fact]
    public async Task ExportarAsync_AlTerminar_DeberiaRestaurarColumnaInicioContenidoEnDos()
    {
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var servicio = CrearServicio(excelBuilder: builder);
        var request = CrearRequestValido();

        await servicio.ExportarAsync(request);

        Assert.Equal(2, builder.ObtenerColumnaInicioContenidoExportacion());
    }

    /// <summary>
    /// El <c>finally</c> del export debe desactivar la estimación de altura de filtros para no afectar otros usos del builder en el mismo scope.
    /// </summary>
    [Fact]
    public async Task ExportarAsync_AlTerminar_DeberiaDejarEstimacionAlturaFiltrosCabeceraDesactivada()
    {
        var mockBlob = new Mock<IBlobStorageGrpcClient>();
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c["Exportacion:LogoUrlIzquierdo"]).Returns((string?)null);
        var builder = new ExcelReporteBuilder(null, mockBlob.Object, mockConfig.Object);
        var servicio = CrearServicio(excelBuilder: builder);
        var request = CrearRequestValido();

        await servicio.ExportarAsync(request);

        Assert.False(ObtenerEstimacionAlturaFiltrosCabeceraDesdeCampo(builder));
    }
}
