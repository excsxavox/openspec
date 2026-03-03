using AutoMapper;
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
/// Pruebas unitarias para <see cref="SiniestrosRepositorio"/>.
/// </summary>
public class SiniestrosRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IMapper> _mockMapper;
    private readonly SiniestrosRepositorio _repositorio;

    public SiniestrosRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockMapper = new Mock<IMapper>();
        _repositorio = new SiniestrosRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object,
            _mockMapper.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new SiniestrosRepositorio(null!, _mockLogger.Object, _mockMapper.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new SiniestrosRepositorio(_mockDbContextFactory.Object, null!, _mockMapper.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConMapperNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new SiniestrosRepositorio(_mockDbContextFactory.Object, _mockLogger.Object, null!));

        Assert.Equal("mapper", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarSiniestrosAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new ReporteSiniestrosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarSiniestrosAsync(request, 1, 25, CancellationToken.None));

        Assert.Equal("Error al consultar siniestros", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error al consultar siniestros")),
                excepcion,
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarSiniestrosParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new ReporteSiniestrosExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarSiniestrosParaExportarAsync(request, CancellationToken.None));

        Assert.Equal("Error al consultar siniestros para exportar", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task ConsultarSiniestrosAsync_ConCancellationTokenCancelado_DeberiaLanzarErrorOperacionExceptionConOperationCanceledComoInner()
    {
        var request = new ReporteSiniestrosConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarSiniestrosAsync(request, 1, 25, cancellationToken));

        Assert.Equal("Error al consultar siniestros", ex.Message);
        Assert.IsType<OperationCanceledException>(ex.InnerException);
    }
}
