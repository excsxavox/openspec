using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="CuotasCobradasRepositorio"/>.
/// </summary>
public class CuotasCobradasRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly CuotasCobradasRepositorio _repositorio;

    public CuotasCobradasRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new CuotasCobradasRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CuotasCobradasRepositorio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CuotasCobradasRepositorio(_mockDbContextFactory.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerFiltrosAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ObtenerFiltrosAsync(CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al obtener filtros",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCuotasCobradasAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteCuotasCobradasConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarCuotasCobradasAsync(request, null, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar cuotas cobradas",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCuotasCobradasParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteCuotasCobradasExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarCuotasCobradasParaExportarAsync(request, null, fechaHasta, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al exportar cuotas cobradas",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCuotasCobradasAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteCuotasCobradasConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarCuotasCobradasAsync(request, null, fechaHasta, 1, 25, cancellationToken));
    }
}
