using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.CasosUso;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerFiltrosVentasDesempenoCasoDeUso"/>.
/// </summary>
public class ObtenerFiltrosVentasDesempenoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentasDesempenoRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerFiltrosVentasDesempenoCasoDeUso _casoDeUso;

    public ObtenerFiltrosVentasDesempenoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentasDesempenoRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerFiltrosVentasDesempenoCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFiltrosVentasDesempenoCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFiltrosVentasDesempenoCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarFiltros()
    {
        var filtrosEsperados = CrearFiltrosVentasDesempeno();
        _mockRepositorio
            .Setup(r => r.ObtenerFiltrosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtrosEsperados);

        var resultado = await _casoDeUso.EjecutarAsync();

        Assert.NotNull(resultado);
        Assert.Equal(filtrosEsperados.Sponsors, resultado.Sponsors);
        Assert.Equal(filtrosEsperados.TiposProducto, resultado.TiposProducto);
        Assert.Equal(filtrosEsperados.Productos, resultado.Productos);
        Assert.Equal(filtrosEsperados.Planes, resultado.Planes);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRegistrarErrorYLanzar()
    {
        var excepcion = new InvalidOperationException("Error de base de datos");
        _mockRepositorio
            .Setup(r => r.ObtenerFiltrosAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(
            () => _casoDeUso.EjecutarAsync());

        Assert.Equal(excepcion, ex.InnerException);
        _mockLogger.Verify(
            l => l.Error(
                "Error al obtener filtros",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d["Mensaje"] == "Error de base de datos")),
            Times.Once);
    }

    private static ReporteVentasDesempenoFiltrosDto CrearFiltrosVentasDesempeno()
    {
        return new ReporteVentasDesempenoFiltrosDto(
            Sponsors: [new SponsorFiltroDto("1", "SP001", "Sponsor Test")],
            TiposProducto: [new TipoProductoFiltroDto("1", "Persona")],
            Productos: [new ProductoFiltroDto("1", "PRD001", "Producto Test", "1")],
            Planes: [new PlanFiltroDto("1", "PLN001", "Plan Test", "1")],
            Zonificaciones: []);
    }
}
