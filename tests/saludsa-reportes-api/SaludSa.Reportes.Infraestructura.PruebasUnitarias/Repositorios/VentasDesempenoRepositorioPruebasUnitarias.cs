using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="VentasDesempenoRepositorio"/>.
/// </summary>
public class VentasDesempenoRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly VentasDesempenoRepositorio _repositorio;

    public VentasDesempenoRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLogger = new Mock<ILoggerPort>();
        _repositorio = new VentasDesempenoRepositorio(
            _mockDbContextFactory.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentasDesempenoRepositorio(null!, _mockLogger.Object));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentasDesempenoRepositorio(_mockDbContextFactory.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerFiltrosAsync_Exitoso_DeberiaRetornarFiltrosVacios()
    {
        // ObtenerFiltrosAsync no usa DbContext, solo retorna listas vacías
        var resultado = await _repositorio.ObtenerFiltrosAsync(CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Sponsors);
        Assert.Empty(resultado.TiposProducto);
        Assert.Empty(resultado.Productos);
        Assert.Empty(resultado.Planes);
    }

    [Fact]
    public async Task ConsultarVentasDesempenoAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var request = new ReporteVentasDesempenoConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarVentasDesempenoAsync(request, 1, 25, CancellationToken.None));

        Assert.Contains("Error al consultar ventas y desempeño", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar ventas y desempeño",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarVentasDesempenoParaExportarAsync_ConExcepcionDelDbContext_DeberiaRegistrarErrorYLanzarInvalidOperationException()
    {
        var request = new ReporteVentasDesempenoExportarRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarVentasDesempenoParaExportarAsync(request, CancellationToken.None));

        Assert.Contains("Error al consultar ventas y desempeño para exportar", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);

        _mockLogger.Verify(
            l => l.Error(
                "Error al consultar ventas y desempeño para exportar",
                excepcion,
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Mensaje"))),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarVentasDesempenoAsync_ConCancellationTokenCancelado_DeberiaLanzarInvalidOperationException()
    {
        var request = new ReporteVentasDesempenoConsultaRequest(
            FechaHasta: "13/02/2024",
            FechaDesde: "01/02/2024");

        var cancellationToken = new CancellationToken(true);

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.ConsultarVentasDesempenoAsync(request, 1, 25, cancellationToken));

        Assert.Contains("Error al consultar ventas y desempeño", ex.Message);
        Assert.IsType<OperationCanceledException>(ex.InnerException);
    }
}
