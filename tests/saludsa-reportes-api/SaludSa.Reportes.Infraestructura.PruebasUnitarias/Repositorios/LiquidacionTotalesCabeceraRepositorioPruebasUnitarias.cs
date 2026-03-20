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
/// Pruebas unitarias para <see cref="LiquidacionTotalesCabeceraRepositorio"/>.
/// </summary>
public class LiquidacionTotalesCabeceraRepositorioPruebasUnitarias
{
    private const string FechaHastaValida = "31/01/2024";
    private const string FechaDesdeValida = "01/01/2024";

    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockFabricaContexto;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly LiquidacionTotalesCabeceraRepositorio _repositorio;

    public LiquidacionTotalesCabeceraRepositorioPruebasUnitarias()
    {
        _mockFabricaContexto = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new LiquidacionTotalesCabeceraRepositorio(
            _mockFabricaContexto.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionTotalesCabeceraRepositorio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionTotalesCabeceraRepositorio(_mockFabricaContexto.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        Assert.NotNull(_repositorio);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesCabeceraAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("Error de conexión");
        _mockFabricaContexto
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(FechaHastaValida, FechaDesdeValida);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionTotalesCabeceraAsync(solicitud, 1, 25, CancellationToken.None));

        Assert.Contains("totales cabecera", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al consultar liquidación totales cabecera", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesCabeceraParaExportarAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("Error al exportar");
        _mockFabricaContexto
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var exportar = new LiquidacionTotalesCabeceraExportarRequest(FechaHastaValida, FechaDesdeValida);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionTotalesCabeceraParaExportarAsync(exportar, CancellationToken.None));

        Assert.Contains("totales cabecera", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al exportar liquidación totales cabecera", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesCabeceraAsync_ConBaseVacia_DeberiaRetornarSinRegistros()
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
        var resultado = await _repositorio.ConsultarLiquidacionTotalesCabeceraAsync(
            solicitud,
            pagina: 1,
            tamanoPagina: 25,
            CancellationToken.None);

        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesCabeceraParaExportarAsync_ConBaseVacia_DeberiaRetornarListaVacia()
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

        var exportar = new LiquidacionTotalesCabeceraExportarRequest(FechaHastaValida, FechaDesdeValida);
        var datos = await _repositorio.ConsultarLiquidacionTotalesCabeceraParaExportarAsync(exportar, CancellationToken.None);

        Assert.NotNull(datos);
        Assert.Empty(datos);
    }

    [Fact]
    public async Task ConsultarLiquidacionTotalesCabeceraAsync_ConFechaHastaInvalida_DeberiaEnvolverArgumentExceptionEnErrorOperacionException()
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

        var solicitud = new LiquidacionTotalesCabeceraConsultaRequest(FechaHasta: "", FechaDesde: FechaDesdeValida);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionTotalesCabeceraAsync(solicitud, 1, 25, CancellationToken.None));

        Assert.IsType<ArgumentException>(ex.InnerException);
        _mockLogger.Verify(
            l => l.Error("Error al consultar liquidación totales cabecera", It.IsAny<ArgumentException>()),
            Times.Once);
    }
}
