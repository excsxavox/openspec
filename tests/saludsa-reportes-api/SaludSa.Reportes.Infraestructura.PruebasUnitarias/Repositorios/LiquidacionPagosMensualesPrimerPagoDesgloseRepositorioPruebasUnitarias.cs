using Microsoft.EntityFrameworkCore;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="LiquidacionPagosMensualesPrimerPagoDesgloseRepositorio"/>.
/// </summary>
public class LiquidacionPagosMensualesPrimerPagoDesgloseRepositorioPruebasUnitarias
{
    private const string FechaHastaValida = "31/01/2024";
    private const string FechaDesdeValida = "01/01/2024";

    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockFabricaContexto;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly LiquidacionPagosMensualesPrimerPagoDesgloseRepositorio _repositorio;

    public LiquidacionPagosMensualesPrimerPagoDesgloseRepositorioPruebasUnitarias()
    {
        _mockFabricaContexto = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new LiquidacionPagosMensualesPrimerPagoDesgloseRepositorio(
            _mockFabricaContexto.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionPagosMensualesPrimerPagoDesgloseRepositorio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionPagosMensualesPrimerPagoDesgloseRepositorio(_mockFabricaContexto.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        Assert.NotNull(_repositorio);
    }

    [Fact]
    public async Task ConsultarPagosMensualesPrimerPagoDesgloseAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("Error de conexión");
        _mockFabricaContexto
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(FechaHastaValida, FechaDesdeValida);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarPagosMensualesPrimerPagoDesgloseAsync(solicitud, 1, 25, CancellationToken.None));

        Assert.Contains("primer pago desglose", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al consultar liquidación pagos mensuales primer pago desglose", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarPagosMensualesPrimerPagoDesgloseParaExportarAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("Error de exportación");
        _mockFabricaContexto
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var exportar = new LiquidacionTotalesCabeceraExportarRequest(FechaHastaValida, FechaDesdeValida);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarPagosMensualesPrimerPagoDesgloseParaExportarAsync(exportar, CancellationToken.None));

        Assert.Contains("primer pago desglose", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al exportar liquidación pagos mensuales primer pago desglose", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarPagosMensualesPrimerPagoDesgloseAsync_ConBaseVacia_DeberiaRetornarSinRegistros()
    {
        _mockFabricaContexto
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                var opciones = new DbContextOptionsBuilder<ReportesDbContext>()
                    .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                    .Options;
                return new ReportesDbContext(opciones);
            });

        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(FechaHastaValida, FechaDesdeValida);
        var resultado = await _repositorio.ConsultarPagosMensualesPrimerPagoDesgloseAsync(
            solicitud,
            pagina: 1,
            tamanoPagina: 25,
            CancellationToken.None);

        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
    }
}
