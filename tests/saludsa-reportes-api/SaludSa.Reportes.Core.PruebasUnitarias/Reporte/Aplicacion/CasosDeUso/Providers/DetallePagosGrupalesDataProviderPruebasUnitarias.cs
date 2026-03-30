using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosDeUso.Providers;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso.Providers;

/// <summary>
/// Pruebas unitarias para <see cref="DetallePagosGrupalesDataProvider"/>.
/// </summary>
public class DetallePagosGrupalesDataProviderPruebasUnitarias
{
    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DetallePagosGrupalesDataProvider(null!));

        Assert.Equal("consultarDetallePagosGrupalesCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void NombreReporte_DeberiaSerReporteDeDetalleDePagosGrupales()
    {
        var mockRepositorio = new Mock<IDetallePagosRepositorio>();
        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ConsultarDetallePagosGrupalesCasoDeUso(mockRepositorio.Object, mockLogger.Object);
        var provider = new DetallePagosGrupalesDataProvider(casoDeUso);

        Assert.Equal("REPORTE DE DETALLE DE PAGOS GRUPALES", provider.NombreReporte);
    }

    [Fact]
    public async Task ObtenerDatosAsync_DeberiaDelegarEnCasoDeUsoSinPaginacionYRetornarDatos()
    {
        var datosEsperados = new List<ReporteDetallePagosGrupalesItemDto>
        {
            new() { Producto = "P1", PlanProducto = "Pl1", TotalTitulares = 1, Orden = 1 }
        };
        var mockRepositorio = new Mock<IDetallePagosRepositorio>();
        mockRepositorio
            .Setup(r => r.ConsultarDetallePagosGrupalesAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime>(),
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datosEsperados, datosEsperados.Count));

        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ConsultarDetallePagosGrupalesCasoDeUso(mockRepositorio.Object, mockLogger.Object);
        var provider = new DetallePagosGrupalesDataProvider(casoDeUso);
        var request = new ReporteDetallePagosExportarRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026");

        var resultado = await provider.ObtenerDatosAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Same(datosEsperados, resultado);
    }

    [Fact]
    public async Task ObtenerDatosAsync_DeberiaMapearFiltrosDinamicosYProductosPlanesAlConsultaRequest()
    {
        var datosEsperados = new List<ReporteDetallePagosGrupalesItemDto>();
        ReporteDetallePagosConsultaRequest? capturado = null;

        var mockRepositorio = new Mock<IDetallePagosRepositorio>();
        mockRepositorio
            .Setup(r => r.ConsultarDetallePagosGrupalesAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime>(),
                null,
                null,
                It.IsAny<CancellationToken>()))
            .Callback<ReporteDetallePagosConsultaRequest, DateTime, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturado = req)
            .ReturnsAsync((datosEsperados, 0));

        var mockLogger = new Mock<ILoggerPort>();
        var casoDeUso = new ConsultarDetallePagosGrupalesCasoDeUso(mockRepositorio.Object, mockLogger.Object);
        var provider = new DetallePagosGrupalesDataProvider(casoDeUso);
        var request = new ReporteDetallePagosExportarRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026",
            Productos: new List<string> { "10" },
            Planes: new List<string> { "20" })
        {
            FiltrosDinamicos = new Dictionary<string, System.Text.Json.JsonElement>
            {
                ["clave"] = System.Text.Json.JsonSerializer.SerializeToElement("valor")
            }
        };

        _ = await provider.ObtenerDatosAsync(request, CancellationToken.None);

        Assert.NotNull(capturado);
        Assert.Equal(request.FechaHasta, capturado.FechaHasta);
        Assert.Equal(request.FechaDesde, capturado.FechaDesde);
        Assert.Equal(request.Productos, capturado.Productos);
        Assert.Equal(request.Planes, capturado.Planes);
        Assert.NotNull(capturado.FiltrosDinamicos);
        Assert.Equal("valor", capturado.FiltrosDinamicos["clave"].GetString());
    }
}
