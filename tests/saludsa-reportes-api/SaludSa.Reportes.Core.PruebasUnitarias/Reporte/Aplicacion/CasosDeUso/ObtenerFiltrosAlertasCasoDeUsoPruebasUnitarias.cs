using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerFiltrosAlertasCasoDeUso"/>.
/// </summary>
public class ObtenerFiltrosAlertasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IAlertasRepositorio> _mockRepositorio;
    private readonly Mock<ILogger<ObtenerFiltrosAlertasCasoDeUso>> _mockLogger;
    private readonly ObtenerFiltrosAlertasCasoDeUso _casoDeUso;

    public ObtenerFiltrosAlertasCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IAlertasRepositorio>();
        _mockLogger = new Mock<ILogger<ObtenerFiltrosAlertasCasoDeUso>>();
        _casoDeUso = new ObtenerFiltrosAlertasCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFiltrosAlertasCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerFiltrosAlertasCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarFiltros()
    {
        var filtrosEsperados = CrearFiltrosAlertas();
        _mockRepositorio
            .Setup(r => r.ObtenerFiltrosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtrosEsperados);
        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Information)).Returns(true);

        var resultado = await _casoDeUso.EjecutarAsync();

        Assert.NotNull(resultado);
        Assert.Equal(filtrosEsperados.Sponsors, resultado.Sponsors);
        Assert.Equal(filtrosEsperados.GruposProducto, resultado.GruposProducto);
        Assert.Equal(filtrosEsperados.Productos, resultado.Productos);
        Assert.Equal(filtrosEsperados.Planes, resultado.Planes);
        Assert.Equal(filtrosEsperados.Vendedores, resultado.Vendedores);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaLanzarInvalidOperationException()
    {
        var excepcion = new InvalidOperationException("Error de base de datos");
        _mockRepositorio
            .Setup(r => r.ObtenerFiltrosAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);
        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Error)).Returns(true);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _casoDeUso.EjecutarAsync());

        Assert.Equal("Error al obtener filtros de Alertas", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    private static ReporteAlertasFiltrosDto CrearFiltrosAlertas()
    {
        return new ReporteAlertasFiltrosDto(
            Sponsors: [new SponsorFiltroDto("1", "SP001", "Sponsor Test")],
            GruposProducto: [new TipoProductoFiltroDto("1", "Familia Protegida")],
            Productos: [new ProductoFiltroDto("1", "PRD001", "Producto Test", "1")],
            Planes: [new PlanFiltroDto("1", "PLN001", "Plan Test", "1")],
            Vendedores: [new VendedorFiltroDto("1", "V001", "Vendedor Test", "Asesor")]);
    }
}
