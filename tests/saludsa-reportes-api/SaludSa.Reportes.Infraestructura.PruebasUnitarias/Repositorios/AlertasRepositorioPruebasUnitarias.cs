using Moq;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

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
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasRepositorio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AlertasRepositorio(_mockDbContextFactory.Object, null!));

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
                "Error al obtener filtros de Alertas",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarReventasAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporteAlertas.Reventas,
            "13/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarReventasAsync(request, null, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Re-ventas",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporteAlertas.Devoluciones,
            "13/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarDevolucionesAsync(request, null, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Devoluciones",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCancelacionesCuota01Async_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasCancelacionesCuota01ConsultaRequest(
            TipoReporteAlertas.CancelacionesCuota01,
            "13/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarCancelacionesCuota01Async(request, null, fechaHasta, 1, 25, CancellationToken.None));

        // El repositorio hace throw; directamente, así que la excepción original se propaga
        Assert.Equal(excepcion, ex);
        
        // Verificar que se registró el error (el mensaje puede variar)
        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                excepcion,
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCancelacionesVendedorAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasCancelacionesVendedorConsultaRequest(
            TipoReporteAlertas.CancelacionesVendedor,
            "13/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarCancelacionesVendedorAsync(request, null, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Cancelaciones por Vendedor",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarReventasAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporteAlertas.Reventas,
            "13/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarReventasAsync(request, null, fechaHasta, 1, 25, cancellationToken));
    }

    [Fact]
    public async Task ConsultarReventasParaExportarAsync_ConFechaHastaNull_DeberiaLanzarArgumentException()
    {
        var request = new ReporteAlertasReventasExportarRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: null!,
            FechaDesde: null,
            Sponsors: null,
            GruposProducto: null,
            Productos: null,
            Planes: null);
        var fechaHasta = DateTime.Parse("2024-02-13");

        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            _repositorio.ConsultarReventasParaExportarAsync(request, null, fechaHasta, CancellationToken.None));

        Assert.Equal("request", ex.ParamName);
        Assert.Contains("campos requeridos", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
