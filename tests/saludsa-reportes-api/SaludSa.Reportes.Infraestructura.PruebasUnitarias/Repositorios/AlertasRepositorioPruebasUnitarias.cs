using Moq;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;
using Reportes.Infraestructura.Data;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="AlertasRepositorio"/>.
/// </summary>
public class AlertasRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly AlertasRepositorio _repositorio;

    public AlertasRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new AlertasRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasRepositorio(null!, mockLogger.Object));
        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var mockFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasRepositorio(mockFactory.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Devoluciones",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDevolucionesParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarDevolucionesParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Devoluciones para exportar",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 25, cancellationToken));
    }

    [Fact]
    public async Task ConsultarDevolucionesParaExportarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: null!,
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarDevolucionesParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));
    }
}
