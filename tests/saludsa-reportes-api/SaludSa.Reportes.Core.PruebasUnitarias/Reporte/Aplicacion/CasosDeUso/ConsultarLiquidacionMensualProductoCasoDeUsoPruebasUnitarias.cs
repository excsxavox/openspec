using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarLiquidacionMensualProductoCasoDeUso"/>.
/// </summary>
public class ConsultarLiquidacionMensualProductoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILiquidacionMensualProductoRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarLiquidacionMensualProductoCasoDeUso _casoDeUso;

    public ConsultarLiquidacionMensualProductoCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ILiquidacionMensualProductoRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarLiquidacionMensualProductoCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionMensualProductoCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionMensualProductoCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = new ReporteLiquidacionMensualProductoConsultaRequest("2025-11");
        var datos = CrearDatosMensualProducto();
        const int totalRegistros = 50;
        const int pagina = 1;
        const int tamanoPagina = 25;

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionMensualProductoAsync(
                It.IsAny<ReporteLiquidacionMensualProductoConsultaRequest>(),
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
        var request = new ReporteLiquidacionMensualProductoConsultaRequest("2025-11");
        var datos = CrearDatosMensualProducto();

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionMensualProductoParaExportarAsync(
                It.IsAny<ReporteLiquidacionMensualProductoExportarRequest>(),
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
        var request = new ReporteLiquidacionMensualProductoConsultaRequest("");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaEnvolverEnErrorOperacionException()
    {
        var request = new ReporteLiquidacionMensualProductoConsultaRequest("2025-11");
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionMensualProductoAsync(
                It.IsAny<ReporteLiquidacionMensualProductoConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Contains("Error al consultar liquidación mensual producto", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltrosValidos_DeberiaPasarRequestAlRepositorio()
    {
        var request = new ReporteLiquidacionMensualProductoConsultaRequest("2025-10");
        var datos = CrearDatosMensualProducto();
        const int totalRegistros = 10;

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionMensualProductoAsync(
                It.Is<ReporteLiquidacionMensualProductoConsultaRequest>(req => req.FechaAnioMes == "2025-10"),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 25);

        Assert.NotNull(resultado);
        _mockRepositorio.Verify(
            r => r.ConsultarLiquidacionMensualProductoAsync(
                It.Is<ReporteLiquidacionMensualProductoConsultaRequest>(req => req.FechaAnioMes == "2025-10"),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static List<ReporteLiquidacionMensualProductoItemDto> CrearDatosMensualProducto()
    {
        return
        [
            new ReporteLiquidacionMensualProductoItemDto
            {
                FechaAnioMes = "2025-11",
                Sponsor = "Sponsor Test",
                Producto = "Producto Test",
                MontoTotal = 5000,
                NumeroPagos = 20,
                TarifaVigente = "Tarifa 1"
            }
        ];
    }
}
