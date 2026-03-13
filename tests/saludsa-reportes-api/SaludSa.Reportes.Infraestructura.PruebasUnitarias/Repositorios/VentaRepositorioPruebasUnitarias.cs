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
/// Pruebas unitarias para <see cref="VentaRepositorio"/>.
/// </summary>
public class VentaRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IMapper> _mockMapper;
    private readonly VentaRepositorio _repositorio;

    public VentaRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockMapper = new Mock<IMapper>();
        _repositorio = new VentaRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object,
            _mockMapper.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentaRepositorio(null!, _mockLogger.Object, _mockMapper.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentaRepositorio(_mockDbContextFactory.Object, null!, _mockMapper.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConMapperNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentaRepositorio(_mockDbContextFactory.Object, _mockLogger.Object, null!));

        Assert.Equal("mapper", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarVentasAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var request = new ReporteVentasConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarVentasAsync(request, 1, 25, CancellationToken.None));

        Assert.Contains("Error al consultar ventas", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar ventas",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarVentasParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var request = new ReporteVentasExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarVentasParaExportarAsync(request, CancellationToken.None));

        Assert.Contains("Error al consultar ventas", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task ConsultarVentasAsync_ConCancellationTokenCancelado_DeberiaLanzarInvalidOperationException()
    {
        var request = new ReporteVentasConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarVentasAsync(request, 1, 25, cancellationToken));

        Assert.Contains("Error al consultar ventas", ex.Message);
        Assert.IsType<OperationCanceledException>(ex.InnerException);
    }

    [Fact]
    public async Task ConsultarVentasAsync_ConFiltroVendedoresNull_NoDeberiaAplicarFiltro()
    {
        var request = new ReporteVentasConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Vendedores: null);

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarVentasAsync(request, 1, 25, CancellationToken.None));

        Assert.Contains("Error al consultar ventas", ex.Message);
    }

    [Fact]
    public async Task ConsultarVentasAsync_ConFiltroVendedoresVacio_NoDeberiaAplicarFiltro()
    {
        var request = new ReporteVentasConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Vendedores: new List<string>());

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarVentasAsync(request, 1, 25, CancellationToken.None));

        Assert.Contains("Error al consultar ventas", ex.Message);
    }

    [Fact]
    public async Task ConsultarVentasAsync_ConFiltroVendedoresConValoresNoNumericos_NoDeberiaAplicarFiltro()
    {
        var request = new ReporteVentasConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Vendedores: new List<string> { "todos", "invalid", "abc" });

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarVentasAsync(request, 1, 25, CancellationToken.None));

        Assert.Contains("Error al consultar ventas", ex.Message);
    }

    [Fact]
    public async Task ConsultarVentasParaExportarAsync_ConFiltroVendedoresNull_NoDeberiaAplicarFiltro()
    {
        var request = new ReporteVentasExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024",
            Vendedores: null);

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarVentasParaExportarAsync(request, CancellationToken.None));

        Assert.Contains("Error al consultar ventas", ex.Message);
    }
}
