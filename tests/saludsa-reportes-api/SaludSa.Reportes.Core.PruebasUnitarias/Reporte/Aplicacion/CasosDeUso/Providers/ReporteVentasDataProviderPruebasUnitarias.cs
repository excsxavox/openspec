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

    [Fact]
    public async Task ObtenerDatosAsync_DeberiaRetornarItemsConFechaPrimerPagoPrimerPagoYNombrePlanNormalizado()
    {
        var fechaPrimer = new DateTime(2025, 3, 10, 0, 0, 0, DateTimeKind.Unspecified);
        var datosEsperados = new List<ReporteVentasItemDto>
        {
            new(
                Sucursal: "Agencia 1",
                IdentificacionVendedor: "V1",
                NombreVendedor: "Vend 1",
                IdentificacionTitular: "C1",
                NombreTitular: "Cli 1",
                NumeroCertificado: "CERT-99",
                FechaPrimerPago: fechaPrimer,
                PrimerPago: "No",
                FormaPago: "Débito",
                TipoDeCuenta: "Corriente",
                FechaVenta: "09/03/2025",
                TipoVenta: "Referida",
                Estado: "Vigente",
                MontoPago: 250m,
                Plan: "PRODUCTO SIN PLAN",
                NombrePlanNormalizado: "Producto X")
        };
        var mockRepositorio = new Mock<IVentaRepositorio>();
        mockRepositorio
            .Setup(r => r.ConsultarVentasParaExportarAsync(
                It.IsAny<ReporteVentasExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosEsperados);

        var casoDeUso = new ConsultarVentasCasoDeUso(mockRepositorio.Object);
        var provider = new ReporteVentasDataProvider(casoDeUso);
        var request = new ReporteVentasExportarRequest(FechaHasta: "31/12/2025");

        var resultado = await provider.ObtenerDatosAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        var item = Assert.Single(resultado);
        Assert.Equal(fechaPrimer, item.FechaPrimerPago);
        Assert.Equal("No", item.PrimerPago);
        Assert.Equal("PRODUCTO SIN PLAN", item.Plan);
        Assert.Equal("Producto X", item.NombrePlanNormalizado);
    }
}
