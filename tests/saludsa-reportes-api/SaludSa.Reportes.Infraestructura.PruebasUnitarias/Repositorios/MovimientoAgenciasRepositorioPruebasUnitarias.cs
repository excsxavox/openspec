using AutoMapper;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="MovimientoAgenciasRepositorio"/>.
/// </summary>
public class MovimientoAgenciasRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IMapper> _mockMapper;
    private readonly MovimientoAgenciasRepositorio _repositorio;

    public MovimientoAgenciasRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockMapper = new Mock<IMapper>();
        _repositorio = new MovimientoAgenciasRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object,
            _mockMapper.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MovimientoAgenciasRepositorio(null!, _mockLogger.Object, _mockMapper.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MovimientoAgenciasRepositorio(_mockDbContextFactory.Object, null!, _mockMapper.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConMapperNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new MovimientoAgenciasRepositorio(_mockDbContextFactory.Object, _mockLogger.Object, null!));

        Assert.Equal("mapper", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "13/02/2024",
            Sponsors: new List<string> { "SPONSOR-001" });

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarMovimientoAgenciasAsync(request, 1, 25, CancellationToken.None));

        // El repositorio hace throw; directamente, así que la excepción original se propaga
        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar movimientos de agencias",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var request = new ReporteMovimientoAgenciasExportarRequest(
            FechaHasta: "13/02/2024",
            Sponsors: new List<string> { "SPONSOR-001" });

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarMovimientoAgenciasParaExportarAsync(request, CancellationToken.None));

        // El repositorio hace throw; directamente, así que la excepción original se propaga
        Assert.Equal(excepcion, ex);
    }

    [Fact]
    public async Task ConsultarMovimientoAgenciasAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteMovimientoAgenciasConsultaRequest(
            FechaHasta: "13/02/2024",
            Sponsors: new List<string> { "SPONSOR-001" });

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarMovimientoAgenciasAsync(request, 1, 25, cancellationToken));
    }
}
