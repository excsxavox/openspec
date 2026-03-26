using System.Text.Json;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="DetallePagosDataProvider"/>.
/// </summary>
public class DetallePagosDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DetallePagosDataProvider(null!));

        Assert.Equal("consultarDetallePagosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeDetalleDePagos()
    {
        var mockRepositorio = new Mock<IDetallePagosRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ConsultarDetallePagosCasoDeUso(mockRepositorio.Object, mockLogger.Object);
        var provider = new DetallePagosDataProvider(casoDeUso);

        Assert.Equal("REPORTE DE DETALLE DE PAGOS", provider.NombreReporte);
    }

    [Fact]
    public async Task ObtenerDatosAsync_DeberiaDelegarEnCasoDeUsoYRetornarDatos()
    {
        var datosEsperados = new List<ReporteDetallePagosItemDto>
        {
            new ReporteDetallePagosItemDto
            {
                IdPagoCuota = 1,
                NumeroCertificado = "CERT-001",
                PrimaTotal = 100.50m
            }
        };
        var mockRepositorio = new Mock<IDetallePagosRepositorio>();
        mockRepositorio
            .Setup(r => r.ConsultarDetallePagosParaExportarAsync(
                It.IsAny<ReporteDetallePagosExportarRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);

        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ConsultarDetallePagosCasoDeUso(mockRepositorio.Object, mockLogger.Object);
        var provider = new DetallePagosDataProvider(casoDeUso);
        var request = new ReporteDetallePagosExportarRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026");

        var resultado = await provider.ObtenerDatosAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Same(datosEsperados, resultado);
    }

    [Fact]
    public async Task ObtenerDatosAsync_DeberiaPasarProductosPlanesYFiltrosDinamicosAlRepositorio()
    {
        var datosEsperados = new List<ReporteDetallePagosItemDto>();
        var mockRepositorio = new Mock<IDetallePagosRepositorio>();
        mockRepositorio
            .Setup(r => r.ConsultarDetallePagosParaExportarAsync(
                It.Is<ReporteDetallePagosExportarRequest>(req =>
                    req.Productos != null
                    && req.Productos.Count == 1
                    && req.Productos[0] == "PROD-1"
                    && req.Planes != null
                    && req.Planes.Count == 1
                    && req.Planes[0] == "PLAN-A"
                    && req.FiltrosDinamicos != null
                    && req.FiltrosDinamicos.ContainsKey("region")
                    && req.FiltrosDinamicos["region"].GetString() == "R-NORTE"),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);

        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ConsultarDetallePagosCasoDeUso(mockRepositorio.Object, mockLogger.Object);
        var provider = new DetallePagosDataProvider(casoDeUso);
        var request = new ReporteDetallePagosExportarRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026",
            Productos: new List<string> { "PROD-1" },
            Planes: new List<string> { "PLAN-A" })
        {
            FiltrosDinamicos = new Dictionary<string, JsonElement>
            {
                ["region"] = JsonSerializer.SerializeToElement("R-NORTE")
            }
        };

        var resultado = await provider.ObtenerDatosAsync(request, CancellationToken.None);

        Assert.Same(datosEsperados, resultado);
        mockRepositorio.Verify(
            r => r.ConsultarDetallePagosParaExportarAsync(
                It.IsAny<ReporteDetallePagosExportarRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
