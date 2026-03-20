using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="LiquidacionCobrosNoRealizadosDesgloceRepositorio"/>.
/// La consulta usa SQL directo (<c>FromSqlRaw</c>); las pruebas cubren constructores y manejo de errores de la factoría.
/// </summary>
public class LiquidacionCobrosNoRealizadosDesgloceRepositorioPruebasUnitarias
{
    private const string FechaHastaValida = "31/01/2024";
    private const string FechaDesdeValida = "01/01/2024";

    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockFabricaContexto;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly LiquidacionCobrosNoRealizadosDesgloceRepositorio _repositorio;

    public LiquidacionCobrosNoRealizadosDesgloceRepositorioPruebasUnitarias()
    {
        _mockFabricaContexto = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new LiquidacionCobrosNoRealizadosDesgloceRepositorio(
            _mockFabricaContexto.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionCobrosNoRealizadosDesgloceRepositorio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionCobrosNoRealizadosDesgloceRepositorio(_mockFabricaContexto.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        Assert.NotNull(_repositorio);
    }

    [Fact]
    public async Task ConsultarCobrosNoRealizadosDesgloceAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("Error de conexión");
        _mockFabricaContexto
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(FechaHastaValida, FechaDesdeValida);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarCobrosNoRealizadosDesgloceAsync(solicitud, 1, 25, CancellationToken.None));

        Assert.Contains("cobros no realizados desglose", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al consultar liquidación cobros no realizados desglose", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCobrosNoRealizadosDesgloceParaExportarAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("Error al exportar");
        _mockFabricaContexto
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var exportar = new LiquidacionTotalesCabeceraExportarRequest(FechaHastaValida, FechaDesdeValida);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarCobrosNoRealizadosDesgloceParaExportarAsync(exportar, CancellationToken.None));

        Assert.Contains("cobros no realizados desglose", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al exportar liquidación cobros no realizados desglose", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCobrosNoRealizadosDesgloceAsync_ConCancelacionEnFabrica_DeberiaEnvolverEnErrorOperacionException()
    {
        var excepcionCancelacion = new OperationCanceledException();
        _mockFabricaContexto
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionCancelacion);

        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(FechaHastaValida, FechaDesdeValida);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarCobrosNoRealizadosDesgloceAsync(solicitud, 1, 25, CancellationToken.None));

        Assert.Equal(excepcionCancelacion, ex.InnerException);
    }
}
