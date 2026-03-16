using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Repositorios;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="CancelacionRepositorio"/>.
/// </summary>
public class CancelacionRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IMapper> _mockMapper;
    private readonly Mock<IResolverNombresPlanesServicio> _mockResolverNombresPlanes;
    private readonly CancelacionRepositorio _repositorio;

    public CancelacionRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockMapper = new Mock<IMapper>();
        _mockResolverNombresPlanes = new Mock<IResolverNombresPlanesServicio>();
        _repositorio = new CancelacionRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object,
            _mockMapper.Object,
            _mockResolverNombresPlanes.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CancelacionRepositorio(null!, _mockLogger.Object, _mockMapper.Object, _mockResolverNombresPlanes.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CancelacionRepositorio(_mockDbContextFactory.Object, null!, _mockMapper.Object, _mockResolverNombresPlanes.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConMapperNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CancelacionRepositorio(_mockDbContextFactory.Object, _mockLogger.Object, null!, _mockResolverNombresPlanes.Object));

        Assert.Equal("mapper", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConResolverNombresPlanesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CancelacionRepositorio(_mockDbContextFactory.Object, _mockLogger.Object, _mockMapper.Object, null!));

        Assert.Equal("resolverNombresPlanes", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarCancelacionesAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var request = new ReporteCancelacionesFiltrosRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarCancelacionesAsync(request, 1, 25, CancellationToken.None));

        // El repositorio hace throw; directamente, así que la excepción original se propaga
        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar cancelaciones",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCancelacionesParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var request = new ReporteCancelacionesFiltrosRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarCancelacionesParaExportarAsync(request, CancellationToken.None));

        // El repositorio hace throw; directamente, así que la excepción original se propaga
        Assert.Equal(excepcion, ex);
    }

    [Fact]
    public async Task ConsultarCancelacionesAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteCancelacionesFiltrosRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarCancelacionesAsync(request, 1, 25, cancellationToken));
    }

    [Fact]
    public async Task ConsultarCancelacionesParaExportarAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteCancelacionesFiltrosRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarCancelacionesParaExportarAsync(request, cancellationToken));
    }

    [Fact]
    public async Task ConsultarCancelacionesAsync_ConFechaHastaInvalida_DeberiaLanzarArgumentException()
    {
        var request = new ReporteCancelacionesFiltrosRequest(
            FechaHasta: "fecha-invalida",
            FechaDesde: "01/02/2024");

        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportesDbContext(options));

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarCancelacionesAsync(request, 1, 25, CancellationToken.None));

        Assert.NotNull(ex.Message);
    }

    [Fact]
    public async Task ConsultarCancelacionesAsync_ConFechaDesdeInvalida_DeberiaLanzarArgumentException()
    {
        var request = new ReporteCancelacionesFiltrosRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "fecha-invalida");

        var options = new DbContextOptionsBuilder<ReportesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReportesDbContext(options));

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarCancelacionesAsync(request, 1, 25, CancellationToken.None));

        Assert.NotNull(ex.Message);
    }
}
