using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarDetallePagosGrupalesCasoDeUso"/>.
/// </summary>
public class ConsultarDetallePagosGrupalesCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IDetallePagosRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarDetallePagosGrupalesCasoDeUso _casoDeUso;

    public ConsultarDetallePagosGrupalesCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IDetallePagosRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarDetallePagosGrupalesCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDetallePagosGrupalesCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDetallePagosGrupalesCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaDelegarConFechaDesdeNormalizadaAlPrimerDiaDelMes()
    {
        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "15/02/2026");
        var datos = new List<ReporteDetallePagosGrupalesItemDto>
        {
            new() { Producto = "TOTAL", PlanProducto = "", TotalTitulares = 1, Orden = 2 }
        };
        const int totalRegistros = 3;
        DateTime? fechaDesdeCapturada = null;

        _mockRepositorio
            .Setup(r => r.ConsultarDetallePagosGrupalesAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ReporteDetallePagosConsultaRequest, DateTime, int?, int?, CancellationToken>(
                (_, fd, _, _, _) => fechaDesdeCapturada = fd)
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 25);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.True(resultado.EsPaginada);
        Assert.NotNull(fechaDesdeCapturada);
        Assert.Equal(new DateTime(2026, 2, 1), fechaDesdeCapturada.Value.Date);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaCompleta()
    {
        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026");
        var datos = new List<ReporteDetallePagosGrupalesItemDto>();

        _mockRepositorio
            .Setup(r => r.ConsultarDetallePagosGrupalesAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime>(),
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, 0));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.EsPaginada);
        Assert.Equal(datos, resultado.Datos);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioLanza_DeberiaEnvolverEnErrorOperacionException()
    {
        var request = new ReporteDetallePagosConsultaRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026");
        _mockRepositorio
            .Setup(r => r.ConsultarDetallePagosGrupalesAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo"));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 10));

        Assert.Contains("Detalle de Pagos Grupales", ex.Message);
        Assert.IsType<InvalidOperationException>(ex.InnerException);
    }

    [Fact]
    public async Task ObtenerFilasDetalleExportacionAsync_DeberiaDelegarConFechaDesdeNormalizadaYMapearRequest()
    {
        var request = new ReporteDetallePagosExportarRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "15/02/2026");
        var esperado = new List<ReporteDetallePagosGrupalesDetalleFilaDto>
        {
            new()
            {
                Producto = "P",
                PlanProducto = "Pl",
                Identificacion = "1",
                NombreCompleto = "N",
                TotalTarifa = 10m
            }
        };
        ReporteDetallePagosConsultaRequest? capturada = null;
        DateTime? fechaDesdeCapturada = null;

        _mockRepositorio
            .Setup(r => r.ConsultarDetallePagosGrupalesFilasDetalleAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .Callback<ReporteDetallePagosConsultaRequest, DateTime, CancellationToken>(
                (req, fd, _) =>
                {
                    capturada = req;
                    fechaDesdeCapturada = fd;
                })
            .ReturnsAsync(esperado);

        var resultado = await _casoDeUso.ObtenerFilasDetalleExportacionAsync(request);

        Assert.Same(esperado, resultado);
        Assert.NotNull(capturada);
        Assert.Equal(request.FechaHasta, capturada.FechaHasta);
        Assert.Equal(request.FechaDesde, capturada.FechaDesde);
        Assert.NotNull(fechaDesdeCapturada);
        Assert.Equal(new DateTime(2026, 2, 1), fechaDesdeCapturada.Value.Date);
    }

    [Fact]
    public async Task ObtenerFilasDetalleExportacionAsync_CuandoRepositorioLanza_DeberiaEnvolverEnErrorOperacionException()
    {
        var request = new ReporteDetallePagosExportarRequest(
            FechaHasta: "09/02/2026",
            FechaDesde: "01/02/2026");
        _mockRepositorio
            .Setup(r => r.ConsultarDetallePagosGrupalesFilasDetalleAsync(
                It.IsAny<ReporteDetallePagosConsultaRequest>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo"));

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.ObtenerFilasDetalleExportacionAsync(request));

        Assert.Contains("Detalle de Pagos Grupales", ex.Message);
        Assert.IsType<InvalidOperationException>(ex.InnerException);
    }
}
