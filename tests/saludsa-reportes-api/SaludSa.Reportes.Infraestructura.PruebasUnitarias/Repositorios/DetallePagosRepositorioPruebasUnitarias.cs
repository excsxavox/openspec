using Microsoft.Extensions.Configuration;
using Moq;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Data;
using Reportes.Infraestructura.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Fabric;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="DetallePagosRepositorio"/>.
/// Cubre validación del constructor y manejo de excepciones (log + ErrorOperacionException).
/// Los totales con SQL crudo y LINQ se validan con BD real o pruebas de integración.
/// </summary>
public class DetallePagosRepositorioPruebasUnitarias
{
    private readonly Mock<IFabricDbContextFactory<ReportesDbContext>> _mockDbContextFactory;
    private readonly Mock<ILoggerPort> _mockLoggerPort;
    private readonly DetallePagosRepositorio _repositorio;

    private static IConfiguration CrearConfiguracionPredeterminada() => new ConfigurationBuilder().Build();

    public DetallePagosRepositorioPruebasUnitarias()
    {
        _mockDbContextFactory = new Mock<IFabricDbContextFactory<ReportesDbContext>>();
        _mockLoggerPort = new Mock<ILoggerPort>();
        _repositorio = new DetallePagosRepositorio(
            _mockDbContextFactory.Object,
            _mockLoggerPort.Object,
            CrearConfiguracionPredeterminada());
    }

    [Fact]
    public void Constructor_ConDbContextFactoryNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DetallePagosRepositorio(null!, _mockLoggerPort.Object, CrearConfiguracionPredeterminada()));

        Assert.Equal("dbContextFactory", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerEventGridNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DetallePagosRepositorio(_mockDbContextFactory.Object, null!, CrearConfiguracionPredeterminada()));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfiguracionNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new DetallePagosRepositorio(_mockDbContextFactory.Object, _mockLoggerPort.Object, null!));

        Assert.Equal("configuracion", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarDetallePagosAsync_ConExcepcionDelContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new ReporteDetallePagosConsultaRequest(FechaHasta: "09/02/2026", FechaDesde: "01/02/2026");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDetallePagosAsync(
                request,
                new DateTime(2026, 2, 1),
                new DateTime(2026, 2, 9),
                1,
                25,
                CancellationToken.None));

        Assert.Equal("Error al consultar detalle de pagos", ex.Message);
        Assert.Same(excepcion, ex.InnerException);
        _mockLoggerPort.Verify(
            l => l.Error("Error al consultar detalle de pagos", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetallePagosParaExportarAsync_ConExcepcionDelContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new ReporteDetallePagosExportarRequest(FechaHasta: "09/02/2026", FechaDesde: "01/02/2026");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ConsultarDetallePagosParaExportarAsync(
                request,
                new DateTime(2026, 2, 1),
                new DateTime(2026, 2, 9),
                CancellationToken.None));

        Assert.Equal("Error al exportar detalle de pagos", ex.Message);
        Assert.Same(excepcion, ex.InnerException);
        _mockLoggerPort.Verify(
            l => l.Error("Error al exportar detalle de pagos", excepcion),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerTotalesDetallePagosAsync_ConExcepcionDelContexto_DeberiaRegistrarErrorYLanzarErrorOperacionException()
    {
        var request = new ReporteDetallePagosConsultaRequest(FechaHasta: "09/02/2026", FechaDesde: "01/02/2026");
        var excepcion = new InvalidOperationException("Error de conexión");

        _mockDbContextFactory
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _repositorio.ObtenerTotalesDetallePagosAsync(
                request,
                new DateTime(2026, 2, 1),
                new DateTime(2026, 2, 9),
                CancellationToken.None));

        Assert.Equal("Error al obtener totales de detalle de pagos", ex.Message);
        Assert.Same(excepcion, ex.InnerException);
        _mockLoggerPort.Verify(
            l => l.Error("Error al obtener totales de detalle de pagos", excepcion),
            Times.Once);
    }
}
