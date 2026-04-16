using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerFiltrosCuotasCobradasCasoDeUso"/>.
/// </summary>
public class ObtenerFiltrosCuotasCobradasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ICuotasCobradasRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerFiltrosCuotasCobradasCasoDeUso _casoDeUso;

    public ObtenerFiltrosCuotasCobradasCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ICuotasCobradasRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerFiltrosCuotasCobradasCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFiltrosCuotasCobradasCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFiltrosCuotasCobradasCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarFiltros()
    {
        var filtrosEsperados = CrearFiltrosCuotasCobradas();
        _mockRepositorio
            .Setup(r => r.ObtenerFiltrosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtrosEsperados);

        var resultado = await _casoDeUso.EjecutarAsync();

        Assert.NotNull(resultado);
        Assert.Equal(filtrosEsperados.Sponsors, resultado.Sponsors);
        Assert.Equal(filtrosEsperados.GruposProducto, resultado.GruposProducto);
        Assert.Equal(filtrosEsperados.Productos, resultado.Productos);
        Assert.Equal(filtrosEsperados.Planes, resultado.Planes);
        Assert.Equal(filtrosEsperados.Zonificaciones, resultado.Zonificaciones);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRegistrarErrorYLanzar()
    {
        var excepcion = new InvalidOperationException("Error de conexión");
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
                It.Is<Dictionary<string, string>>(d => d["Mensaje"] == "Error de conexión")),
            Times.Once);
    }

    private static ReporteCuotasCobradasFiltrosDto CrearFiltrosCuotasCobradas()
    {
        return new ReporteCuotasCobradasFiltrosDto(
            Sponsors: [new SponsorFiltroDto("1", "SP001", "Sponsor Test")],
            GruposProducto: [new GrupoProductoFiltroDto("1", "GRP001", "Grupo Test", "1")],
            Productos: [new ProductoFiltroDto("1", "PRD001", "Producto Test", "1")],
            Planes: [new PlanFiltroDto("1", "PLN001", "Plan Test", "1")],
            Zonificaciones: [new ZonificacionFiltroDto("1", "Z001", "Zona Norte", "Region", null, "1")]);
    }
}
