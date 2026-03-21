using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="LiquidacionTotalesPrimaRepositorio"/>.
/// </summary>
public class LiquidacionTotalesPrimaRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockFabrica;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly LiquidacionTotalesPrimaRepositorio _repositorio;

    public LiquidacionTotalesPrimaRepositorioPruebasUnitarias()
    {
        _mockFabrica = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new LiquidacionTotalesPrimaRepositorio(_mockFabrica.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConFabricaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionTotalesPrimaRepositorio(null!, _mockLogger.Object));

        Assert.Equal("fabricaContexto", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionTotalesPrimaRepositorio(_mockFabrica.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesPrimaAsync_ConExcepcionAlCrearContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/07/2024");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionTotalesPrimaAsync(request, 1, 25, CancellationToken.None));

        Assert.Contains("liquidación totales prima", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al consultar liquidación totales prima", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesPrimaParaExportarAsync_ConExcepcionAlCrearContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new LiquidacionTotalesCabeceraExportarRequest("31/07/2024");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionTotalesPrimaParaExportarAsync(request, CancellationToken.None));

        Assert.Contains("liquidación totales prima", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al exportar liquidación totales prima", excepcion),
            Times.Once);
    }
}
