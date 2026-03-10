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

    #region Constructor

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

    #endregion

    #region ObtenerFiltrosAsync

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
    public async Task ObtenerFiltrosAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ObtenerFiltrosAsync(cancellationToken));
    }

    #endregion

    #region ConsultarReventasAsync

    [Fact]
    public async Task ConsultarReventasAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarReventasAsync(request, fechaDesde, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Re-ventas",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarReventasParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasReventasExportarRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarReventasParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Re-ventas para exportar",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarReventasAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteAlertasReventasConsultaRequest(
            TipoReporte: TipoReporteAlertas.Reventas,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarReventasAsync(request, fechaDesde, fechaHasta, 1, 25, cancellationToken));
    }

    #endregion

    #region ConsultarCancelacionesCuota01Async

    [Fact]
    public async Task ConsultarCancelacionesCuota01Async_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasCancelacionesCuota01ConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesCuota01,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarCancelacionesCuota01Async(request, fechaDesde, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Cancelaciones Cuota 0-1",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCancelacionesCuota01ParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasCancelacionesCuota01ExportarRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesCuota01,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarCancelacionesCuota01ParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Cancelaciones Cuota 0-1 para exportar",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCancelacionesCuota01Async_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteAlertasCancelacionesCuota01ConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesCuota01,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarCancelacionesCuota01Async(request, fechaDesde, fechaHasta, 1, 25, cancellationToken));
    }

    #endregion

    #region ConsultarCancelacionesVendedorAsync

    [Fact]
    public async Task ConsultarCancelacionesVendedorAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasCancelacionesVendedorConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarCancelacionesVendedorAsync(request, fechaDesde, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Cancelaciones por Vendedor",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCancelacionesVendedorParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarExcepcion()
    {
        var request = new ReporteAlertasCancelacionesVendedorExportarRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarCancelacionesVendedorParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));

        Assert.Equal(excepcion, ex);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar Cancelaciones por Vendedor para exportar",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarCancelacionesVendedorAsync_ConCancellationTokenCancelado_DeberiaLanzarOperationCanceledException()
    {
        var request = new ReporteAlertasCancelacionesVendedorConsultaRequest(
            TipoReporte: TipoReporteAlertas.CancelacionesVendedor,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _repositorio.ConsultarCancelacionesVendedorAsync(request, fechaDesde, fechaHasta, 1, 25, cancellationToken));
    }

    #endregion

    #region ConsultarDevolucionesAsync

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
    public async Task ConsultarDevolucionesAsync_ConFiltrosCompletos_DeberiaPasarFiltrosCorrectamente()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Sponsors: ["9"],
            GruposProducto: ["1"],
            Productos: ["2"],
            Planes: ["3"]);
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConFechaDesdeNull_DeberiaFuncionarCorrectamente()
    {
        var request = new ReporteAlertasDevolucionesConsultaRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: null);
        var fechaHasta = DateTime.Parse("2024-02-13");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarDevolucionesAsync(request, null, fechaHasta, 1, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConPaginacionEnPrimeraPagina_DeberiaFuncionarCorrectamente()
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
            _repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 1, 10, CancellationToken.None));

        Assert.Equal(excepcion, ex);
    }

    [Fact]
    public async Task ConsultarDevolucionesAsync_ConPaginacionEnSegundaPagina_DeberiaFuncionarCorrectamente()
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
            _repositorio.ConsultarDevolucionesAsync(request, fechaDesde, fechaHasta, 2, 25, CancellationToken.None));

        Assert.Equal(excepcion, ex);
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

    [Fact]
    public async Task ConsultarDevolucionesParaExportarAsync_ConFiltrosDinamicos_DeberiaPasarFiltrosCorrectamente()
    {
        var request = new ReporteAlertasDevolucionesExportarRequest(
            TipoReporte: TipoReporteAlertas.Devoluciones,
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Sponsors: ["9"],
            GruposProducto: ["1"],
            Productos: ["2"],
            Planes: ["3"]);
        var fechaHasta = DateTime.Parse("2024-02-13");
        var fechaDesde = DateTime.Parse("2024-02-01");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarDevolucionesParaExportarAsync(request, fechaDesde, fechaHasta, CancellationToken.None));

        Assert.Equal(excepcion, ex);
    }

    #endregion
}
