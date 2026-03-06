using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="LiquidacionMensualProductoRepositorio"/>.
/// </summary>
public class LiquidacionMensualProductoRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly LiquidacionMensualProductoRepositorio _repositorio;

    public LiquidacionMensualProductoRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new LiquidacionMensualProductoRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionMensualProductoRepositorio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionMensualProductoRepositorio(_mockDbContextFactory.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        var repositorio = new LiquidacionMensualProductoRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object);

        Assert.NotNull(repositorio);
    }

    [Fact]
    public async Task ConsultarLiquidacionMensualProductoAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new ReporteLiquidacionMensualProductoConsultaRequest("2024-01");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionMensualProductoAsync(request, 1, 25, CancellationToken.None));

        Assert.Contains("liquidación mensual producto", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al consultar liquidación mensual producto", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarLiquidacionMensualProductoParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new ReporteLiquidacionMensualProductoExportarRequest("2024-01");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionMensualProductoParaExportarAsync(request, CancellationToken.None));

        Assert.Contains("liquidación mensual producto", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al exportar liquidación mensual producto", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarLiquidacionMensualProductoAsync_ConExcepcionCancelacion_DeberiaEnvolverEnErrorOperacionException()
    {
        var request = new ReporteLiquidacionMensualProductoConsultaRequest("2024-01");
        var excepcionCancelacion = new OperationCanceledException();

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionCancelacion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionMensualProductoAsync(request, 1, 25, CancellationToken.None));

        Assert.Equal(excepcionCancelacion, ex.InnerException);
    }

    [Fact]
    public async Task ConsultarLiquidacionMensualProductoParaExportarAsync_ConExcepcionCancelacion_DeberiaEnvolverEnErrorOperacionException()
    {
        var request = new ReporteLiquidacionMensualProductoExportarRequest("2024-01");
        var excepcionCancelacion = new OperationCanceledException();

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionCancelacion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionMensualProductoParaExportarAsync(request, CancellationToken.None));

        Assert.Equal(excepcionCancelacion, ex.InnerException);
    }
}
