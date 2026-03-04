using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarLiquidacionDistribucionPrimasCasoDeUso"/>.
/// </summary>
public class ConsultarLiquidacionDistribucionPrimasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILiquidacionDistribucionPrimasRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarLiquidacionDistribucionPrimasCasoDeUso _casoDeUso;

    public ConsultarLiquidacionDistribucionPrimasCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ILiquidacionDistribucionPrimasRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarLiquidacionDistribucionPrimasCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionDistribucionPrimasCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionDistribucionPrimasCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = new ReporteLiquidacionDistribucionPrimasConsultaRequest("2025-11");
        var datos = CrearDatosDistribucionPrimas();
        const int totalRegistros = 50;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionDistribucionPrimasAsync(
                It.IsAny<ReporteLiquidacionDistribucionPrimasConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, pagina, tamanoPagina);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.Equal(pagina, resultado.Pagina);
        Assert.Equal(tamanoPagina, resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaCompleta()
    {
        var request = new ReporteLiquidacionDistribucionPrimasConsultaRequest("2025-11");
        var datos = CrearDatosDistribucionPrimas();

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionDistribucionPrimasParaExportarAsync(
                It.IsAny<ReporteLiquidacionDistribucionPrimasExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Null(resultado.Pagina);
        Assert.Null(resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaAnioMesVacia_DeberiaLanzarArgumentException()
    {
        var request = new ReporteLiquidacionDistribucionPrimasConsultaRequest("");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaEnvolverEnErrorOperacionException()
    {
        var request = new ReporteLiquidacionDistribucionPrimasConsultaRequest("2025-11");
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionDistribucionPrimasAsync(
                It.IsAny<ReporteLiquidacionDistribucionPrimasConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Contains("Error al consultar liquidación distribución primas", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltrosValidos_DeberiaPasarRequestAlRepositorio()
    {
        var request = new ReporteLiquidacionDistribucionPrimasConsultaRequest("2025-10");
        var datos = CrearDatosDistribucionPrimas();
        const int totalRegistros = 10;

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionDistribucionPrimasAsync(
                It.Is<ReporteLiquidacionDistribucionPrimasConsultaRequest>(req => req.FechaAnioMes == "2025-10"),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 25);

        Assert.NotNull(resultado);
        _mockRepositorio.Verify(
            r => r.ConsultarLiquidacionDistribucionPrimasAsync(
                It.Is<ReporteLiquidacionDistribucionPrimasConsultaRequest>(req => req.FechaAnioMes == "2025-10"),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static List<ReporteLiquidacionDistribucionPrimasItemDto> CrearDatosDistribucionPrimas()
    {
        return
        [
            new ReporteLiquidacionDistribucionPrimasItemDto
            {
                FechaAnioMes = "2025-11",
                IdPlanProducto = 1,
                Sponsor = "Sponsor Test",
                MontoTotal = 3000
            }
        ];
    }
}
