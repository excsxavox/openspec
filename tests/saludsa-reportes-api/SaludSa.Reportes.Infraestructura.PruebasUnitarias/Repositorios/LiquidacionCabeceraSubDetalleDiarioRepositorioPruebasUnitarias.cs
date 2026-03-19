using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="LiquidacionCabeceraSubDetalleDiarioRepositorio"/>.
/// </summary>
public class LiquidacionCabeceraSubDetalleDiarioRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockFabrica;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly LiquidacionCabeceraSubDetalleDiarioRepositorio _repositorio;

    public LiquidacionCabeceraSubDetalleDiarioRepositorioPruebasUnitarias()
    {
        _mockFabrica = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new LiquidacionCabeceraSubDetalleDiarioRepositorio(_mockFabrica.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionCabeceraSubDetalleDiarioRepositorio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionCabeceraSubDetalleDiarioRepositorio(_mockFabrica.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarCabeceraSubDetalleDiarioAsync_ConExcepcionAlCrearContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/01/2025");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarCabeceraSubDetalleDiarioAsync(request, 1, 25, CancellationToken.None));

        Assert.Contains("liquidación cabecera sub detalle diario", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al consultar liquidación cabecera sub detalle diario", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCabeceraSubDetalleDiarioParaExportarAsync_ConExcepcionAlCrearContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new LiquidacionTotalesCabeceraExportarRequest("31/01/2025");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarCabeceraSubDetalleDiarioParaExportarAsync(request, CancellationToken.None));

        Assert.Contains("liquidación cabecera sub detalle diario", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al exportar liquidación cabecera sub detalle diario", excepcion),
            Times.Once);
    }
}
