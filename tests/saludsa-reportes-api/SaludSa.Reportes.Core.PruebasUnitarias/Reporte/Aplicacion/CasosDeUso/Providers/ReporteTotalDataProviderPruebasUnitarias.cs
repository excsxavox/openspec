using Moq;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteTotalDataProvider"/>.
/// </summary>
public class ReporteTotalDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteTotalDataProvider(null!));

        Assert.Equal("totalRepositorio", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteTotal()
    {
        var mockRepositorio = new Mock<ITotalRepositorio>();
        var provider = new ReporteTotalDataProvider(mockRepositorio.Object);

        Assert.Equal("REPORTE TOTAL", provider.NombreReporte);
    }

    [Fact]
    public async Task ObtenerDatosAsync_DeberiaDelegarEnRepositorioYRetornarLista()
    {
        var request = new ReporteTotalExportarRequest("31/12/2024", TipoFecha.FechaVenta);
        var datosEsperados = new List<ReporteTotalItemDto>();
        var mockRepositorio = new Mock<ITotalRepositorio>();
        mockRepositorio
            .Setup(r => r.ConsultarTotalesParaExportarAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);
        var provider = new ReporteTotalDataProvider(mockRepositorio.Object);

        var resultado = await provider.ObtenerDatosAsync(request, CancellationToken.None);

        Assert.Same(datosEsperados, resultado);
        mockRepositorio.Verify(
            r => r.ConsultarTotalesParaExportarAsync(request, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
