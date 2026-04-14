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
/// Pruebas unitarias para <see cref="LiquidacionDistribucionPrimasRepositorio"/>.
/// </summary>
public class LiquidacionDistribucionPrimasRepositorioPruebasUnitarias
{
    private const string FechaAnioMesPrueba = "2024-01";

    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockFabrica;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly LiquidacionDistribucionPrimasRepositorio _repositorio;

    public LiquidacionDistribucionPrimasRepositorioPruebasUnitarias()
    {
        _mockFabrica = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new LiquidacionDistribucionPrimasRepositorio(_mockFabrica.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConFabricaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionDistribucionPrimasRepositorio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new LiquidacionDistribucionPrimasRepositorio(_mockFabrica.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarseCorrectamente()
    {
        Assert.NotNull(_repositorio);
    }

    [Fact]
    public async Task ConsultarLiquidacionDistribucionPrimasAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("Error de conexión");
        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var solicitud = new ReporteLiquidacionDistribucionPrimasConsultaRequest(FechaAnioMesPrueba);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionDistribucionPrimasAsync(solicitud, 1, 25, CancellationToken.None));

        Assert.Contains("distribución primas", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al consultar liquidación distribución primas", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarLiquidacionDistribucionPrimasParaExportarAsync_ConFabricaQueLanza_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var excepcion = new InvalidOperationException("Error al exportar");
        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var exportar = new ReporteLiquidacionDistribucionPrimasExportarRequest(FechaAnioMesPrueba);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarLiquidacionDistribucionPrimasParaExportarAsync(exportar, CancellationToken.None));

        Assert.Contains("distribución primas", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error("Error al exportar liquidación distribución primas", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarLiquidacionDistribucionPrimasAsync_ConBaseVacia_DeberiaRetornarSinRegistros()
    {
        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                var opciones = new DbContextOptionsBuilder<ReportesDbContext>()
                    .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                    .Options;
                return new ReportesDbContext(opciones);
            });

        var solicitud = new ReporteLiquidacionDistribucionPrimasConsultaRequest(FechaAnioMesPrueba);
        var resultado = await _repositorio.ConsultarLiquidacionDistribucionPrimasAsync(
            solicitud,
            pagina: 1,
            tamanoPagina: 25,
            CancellationToken.None);

        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    [Fact]
    public async Task ConsultarLiquidacionDistribucionPrimasParaExportarAsync_ConBaseVacia_DeberiaRetornarListaVacia()
    {
        _mockFabrica
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                var opciones = new DbContextOptionsBuilder<ReportesDbContext>()
                    .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                    .Options;
                return new ReportesDbContext(opciones);
            });

        var exportar = new ReporteLiquidacionDistribucionPrimasExportarRequest(FechaAnioMesPrueba);
        var datos = await _repositorio.ConsultarLiquidacionDistribucionPrimasParaExportarAsync(exportar, CancellationToken.None);

        Assert.NotNull(datos);
        Assert.Empty(datos);
    }
}
