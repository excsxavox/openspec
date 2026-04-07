using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="LiquidacionResumenRepositorio"/>.
/// </summary>
public class LiquidacionResumenRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockFabrica;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly LiquidacionResumenRepositorio _repositorio;

    public LiquidacionResumenRepositorioPruebasUnitarias()
    {
        _mockFabrica = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new LiquidacionResumenRepositorio(_mockFabrica.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConFabricaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionResumenRepositorio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionResumenRepositorio(_mockFabrica.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        Assert.NotNull(_repositorio);
    }

    [Fact]
    public async Task ConsultarLiquidacionResumenAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("Error de conexión");
        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var solicitud = new ReporteLiquidacionResumenConsultaRequest("2024-01");

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionResumenAsync(solicitud, 1, 25, CancellationToken.None));

        Assert.Contains("liquidación resumen", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al consultar liquidación resumen", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarLiquidacionResumenParaExportarAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("Error al exportar");
        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var exportar = new ReporteLiquidacionResumenExportarRequest("2024-01");

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionResumenParaExportarAsync(exportar, CancellationToken.None));

        Assert.Contains("liquidación resumen", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al exportar liquidación resumen", excepcion),
            Times.Once);
    }
}
