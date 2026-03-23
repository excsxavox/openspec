using System.Globalization;
using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarTotalesDetallePagosCasoDeUso"/>.
/// </summary>
public class ConsultarTotalesDetallePagosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDetallePagosRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarTotalesDetallePagosCasoDeUso _casoDeUso;

    public ConsultarTotalesDetallePagosCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IDetallePagosRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarTotalesDetallePagosCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarTotalesDetallePagosCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarTotalesDetallePagosCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConRequestValido_DeberiaRetornarTotalesDelRepositorio()
    {
        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026");
        var agregadosRepo = new ReporteDetallePagosTotalesAgregadosDto
        {
            TotalRegistros = 32,
            TotalCobrosPeriodoCantidad = 32,
            TotalCobrosPeriodoValor = 1488.50m,
            TotalCobrosCuentasCantidad = 18,
            TotalCobrosTarjetasCantidad = 14
        };

        _mockRepositorio
            .Setup(r => r.ObtenerTotalesDetallePagosAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agregadosRepo);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        var cultura = CultureInfo.GetCultureInfo("es-EC");
        Assert.Equal(32.ToString("N0", cultura), resultado.TotalRegistros);
        Assert.Equal(1488.50m.ToString("N2", cultura), resultado.TotalCobrosPeriodoValor);
        Assert.Equal("2026-02-01", resultado.FechaDesde);
        Assert.Equal("2026-02-09", resultado.FechaHasta);
    }

    [Fact]
    public async Task ObtenerAgregadosParaExportacionAsync_ConRequestValido_DeberiaRetornarDtoNumericoSinMapearCadenas()
    {
        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026");
        var agregadosRepo = new ReporteDetallePagosTotalesAgregadosDto
        {
            TotalRegistros = 10,
            TotalCobrosPeriodoValor = 99.5m
        };

        _mockRepositorio
            .Setup(r => r.ObtenerTotalesDetallePagosAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agregadosRepo);

        var resultado = await _casoDeUso.ObtenerAgregadosParaExportacionAsync(request);

        Assert.Same(agregadosRepo, resultado);
        Assert.Equal(10, resultado.TotalRegistros);
        Assert.Equal(99.5m, resultado.TotalCobrosPeriodoValor);
    }

    [Fact]
    public async Task EjecutarAsync_SinFechaDesde_DeberiaRetornarFechaDesdeNullYFechaHastaIso()
    {
        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: null);
        var totalesRepo = new ReporteDetallePagosTotalesAgregadosDto { TotalRegistros = 1 };

        _mockRepositorio
            .Setup(r => r.ObtenerTotalesDetallePagosAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(totalesRepo);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Null(resultado.FechaDesde);
        Assert.Equal("2026-02-09", resultado.FechaHasta);
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "",
            FechaDesde: null);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRegistrarErrorYLanzar()
    {
        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: null);
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockRepositorio
            .Setup(r => r.ObtenerTotalesDetallePagosAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request));

        Assert.Equal("Error al consultar totales de detalle de pagos", ex.Message);
        Assert.IsType<InvalidOperationException>(ex.InnerException);
        Assert.Equal("Error de base de datos", ex.InnerException!.Message);
        _mockLogger.Verify(
            l => l.Error("Error al consultar totales de detalle de pagos", excepcion),
            Times.Once);
    }
}
