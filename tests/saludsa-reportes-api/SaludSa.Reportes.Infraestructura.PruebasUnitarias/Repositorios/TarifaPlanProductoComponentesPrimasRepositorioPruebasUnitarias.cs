using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="TarifaPlanProductoComponentesPrimasRepositorio"/>.
/// </summary>
public class TarifaPlanProductoComponentesPrimasRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockFabrica;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly FabricConnectionOptions _opcionesFabric;
    private readonly TarifaPlanProductoComponentesPrimasRepositorio _repositorio;

    public TarifaPlanProductoComponentesPrimasRepositorioPruebasUnitarias()
    {
        _mockFabrica = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _opcionesFabric = new FabricConnectionOptions();
        _repositorio = new TarifaPlanProductoComponentesPrimasRepositorio(
            _mockFabrica.Object,
            _mockLogger.Object,
            _opcionesFabric);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TarifaPlanProductoComponentesPrimasRepositorio(null!, _mockLogger.Object, _opcionesFabric));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TarifaPlanProductoComponentesPrimasRepositorio(_mockFabrica.Object, null!, _opcionesFabric));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConOpcionesFabricNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new TarifaPlanProductoComponentesPrimasRepositorio(_mockFabrica.Object, _mockLogger.Object, null!));

        Assert.Equal("opcionesConexionFabric", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarAsync_ConExcepcionAlCrearContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/07/2024");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarAsync(request, 1, 25, CancellationToken.None));

        Assert.Contains("tarifa plan producto componentes primas", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al consultar tarifa plan producto componentes primas", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarParaExportarAsync_ConExcepcionAlCrearContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new LiquidacionTotalesCabeceraExportarRequest("31/07/2024");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarParaExportarAsync(request, CancellationToken.None));

        Assert.Contains("tarifa plan producto componentes primas", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al exportar tarifa plan producto componentes primas", excepcion),
            Times.Once);
    }
}
