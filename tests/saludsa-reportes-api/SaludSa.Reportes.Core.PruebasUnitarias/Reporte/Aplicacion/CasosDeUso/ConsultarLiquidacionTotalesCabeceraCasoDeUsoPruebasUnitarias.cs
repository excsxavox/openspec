using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarLiquidacionTotalesCabeceraCasoDeUso"/>.
/// </summary>
public class ConsultarLiquidacionTotalesCabeceraCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILiquidacionTotalesCabeceraRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarLiquidacionTotalesCabeceraCasoDeUso _casoDeUso;

    public ConsultarLiquidacionTotalesCabeceraCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ILiquidacionTotalesCabeceraRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarLiquidacionTotalesCabeceraCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionTotalesCabeceraCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionTotalesCabeceraCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("2024-07-31", "2024-07-01");
        var datos = CrearDatos();
        const int totalRegistros = 30;

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionTotalesCabeceraAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 10);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.Equal(1, resultado.Pagina);
        Assert.Equal(10, resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarRespuestaCompleta()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("2024-07-31");
        var datos = CrearDatos();

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionTotalesCabeceraParaExportarAsync(
                It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.NotNull(resultado);
        Assert.Equal(datos, resultado.Datos);
        Assert.Null(resultado.Pagina);
        Assert.Null(resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_ConFechaHastaVacia_DeberiaLanzarArgumentException()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("");

        await Assert.ThrowsAsync<ArgumentException>(() => _casoDeUso.EjecutarAsync(request));
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaEnvolverEnErrorOperacionException()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("2024-07-31");
        var excepcion = new InvalidOperationException("Error de base de datos");

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionTotalesCabeceraAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 25));

        Assert.Contains("Error al consultar liquidación totales cabecera", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    [Fact]
    public async Task EjecutarAsync_ConFiltros_DeberiaPasarRequestAlRepositorio()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest(
            "2024-08-31",
            "2024-08-01",
            Productos: ["1"],
            Planes: ["156"],
            Sponsors: ["42"],
            GrupoProducto: ["10"]);
        var datos = CrearDatos();

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionTotalesCabeceraAsync(
                It.Is<LiquidacionTotalesCabeceraConsultaRequest>(req =>
                    req.FechaHasta == "2024-08-31"
                    && req.FechaDesde == "2024-08-01"
                    && req.Productos!.Contains("1")
                    && req.Planes!.Contains("156")),
                1,
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, 1));

        await _casoDeUso.EjecutarAsync(request, 1, 10);

        _mockRepositorio.Verify(
            r => r.ConsultarLiquidacionTotalesCabeceraAsync(
                It.Is<LiquidacionTotalesCabeceraConsultaRequest>(req => req.FechaHasta == "2024-08-31"),
                1,
                10,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static List<LiquidacionTotalesCabeceraItemDto> CrearDatos()
    {
        return
        [
            new LiquidacionTotalesCabeceraItemDto
            {
                Sponsor = "S1",
                Producto = "P1",
                GrupoProducto = "G1",
                Plan = "Plan1",
                TotalPagos = 100,
                TotalDevoluciones = 0,
                TotalNumeroPagos = 5,
                TotalNumeroDevoluciones = 0,
                VentaTotal = 100
            }
        ];
    }
}
