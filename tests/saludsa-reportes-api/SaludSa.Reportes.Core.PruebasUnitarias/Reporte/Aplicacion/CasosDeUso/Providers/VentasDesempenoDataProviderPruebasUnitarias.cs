using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="VentasDesempenoDataProvider"/>.
/// </summary>
public class VentasDesempenoDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentasDesempenoDataProvider(null!));

        Assert.Equal("consultarVentasDesempenoCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeVentasYDesempeno()
    {
        var mockRepo = new Mock<IVentasDesempenoRepositorio>();
        var mockLogger = new Mock<ILogger<ConsultarVentasDesempenoCasoDeUso>>();
        var casoDeUso = new ConsultarVentasDesempenoCasoDeUso(mockRepo.Object, mockLogger.Object);
        var provider = new VentasDesempenoDataProvider(casoDeUso);

        Assert.Equal("REPORTE DE VENTAS Y DESEMPEÑO", provider.NombreReporte);
    }

    [Fact]
    public async Task ObtenerDatosAsync_DeberiaDelegarEnCasoDeUsoYRetornarDatos()
    {
        var mockRepo = new Mock<IVentasDesempenoRepositorio>();
        var datosEsperados = new List<ReporteVentasDesempenoItemDto>();
        mockRepo
            .Setup(r => r.ConsultarVentasDesempenoParaExportarAsync(
                It.IsAny<ReporteVentasDesempenoExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);

        var mockLogger = new Mock<ILogger<ConsultarVentasDesempenoCasoDeUso>>();
        var casoDeUso = new ConsultarVentasDesempenoCasoDeUso(mockRepo.Object, mockLogger.Object);
        var provider = new VentasDesempenoDataProvider(casoDeUso);
        var request = new ReporteVentasDesempenoExportarRequest(
            FechaHasta: "31/12/2024",
            FechaDesde: null,
            Productos: null,
            Planes: null,
            Sponsors: null,
            Vendedores: null);

        var resultado = await provider.ObtenerDatosAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Same(datosEsperados, resultado);
    }
}
