using Moq;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.CasosUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="ReporteVentasDataProvider"/>.
/// </summary>
public class ReporteVentasDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ReporteVentasDataProvider(null!));

        Assert.Equal("consultarVentasCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeVentas()
    {
        var mockRepositorio = new Mock<IVentaRepositorio>();
        var casoDeUso = new ConsultarVentasCasoDeUso(mockRepositorio.Object);
        var provider = new ReporteVentasDataProvider(casoDeUso);

        Assert.Equal("REPORTE DE VENTAS", provider.NombreReporte);
    }

    [Fact]
    public async Task ObtenerDatosAsync_DeberiaDelegarEnCasoDeUsoYRetornarDatos()
    {
        var mockRepositorio = new Mock<IVentaRepositorio>();
        var datosEsperados = new List<ReporteVentasItemDto>();
        mockRepositorio
            .Setup(r => r.ConsultarVentasParaExportarAsync(
                It.IsAny<ReporteVentasExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);

        var casoDeUso = new ConsultarVentasCasoDeUso(mockRepositorio.Object);
        var provider = new ReporteVentasDataProvider(casoDeUso);
        var request = new ReporteVentasExportarRequest(
            FechaHasta: "31/12/2024",
            FechaDesde: "01/01/2024",
            Productos: null,
            Planes: null,
            Sponsors: null,
            GrupoProducto: null,
            Vendedores: null);

        var resultado = await provider.ObtenerDatosAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Same(datosEsperados, resultado);
    }
}
