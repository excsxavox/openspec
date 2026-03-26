using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="CuotasCobradasDataProvider"/>.
/// </summary>
public class CuotasCobradasDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CuotasCobradasDataProvider(null!));

        Assert.Equal("consultarCuotasCobradasCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeCuotasCobradas()
    {
        var mockCasoDeUso = new Mock<ConsultarCuotasCobradasCasoDeUso>(
            new Mock<ICuotasCobradasRepositorio>().Object,
            new Mock<ILoggerPort>().Object);
        var provider = new CuotasCobradasDataProvider(mockCasoDeUso.Object);

        Assert.Equal("REPORTE DE CUOTAS COBRADAS", provider.NombreReporte);
    }

    [Fact]
    public async Task ObtenerDatosAsync_DeberiaDelegarEnCasoDeUsoYRetornarDatos()
    {
        var mockRepo = new Mock<ICuotasCobradasRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ConsultarCuotasCobradasCasoDeUso(mockRepo.Object, mockLogger.Object);

        var request = new ReporteCuotasCobradasExportarRequest(
            FechaHasta: "31/12/2024",
            FechaDesde: (string?)null,
            Sponsors: null,
            GruposProducto: null,
            Productos: null,
            Planes: null,
            Zonificaciones: null);
        var datosEsperados = new List<ReporteCuotasCobradasItemDto>();
        mockRepo
            .Setup(r => r.ConsultarCuotasCobradasParaExportarAsync(
                It.IsAny<ReporteCuotasCobradasExportarRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);

        var provider = new CuotasCobradasDataProvider(casoDeUso);
        var resultado = await provider.ObtenerDatosAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Same(datosEsperados, resultado);
    }
}
