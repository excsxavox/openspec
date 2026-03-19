using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso"/>.
/// </summary>
public class ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILiquidacionCobrosNoRealizadosDesgloceRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso _casoDeUso;

    public ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ILiquidacionCobrosNoRealizadosDesgloceRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionCobrosNoRealizadosDesgloceCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("15/07/2024");
        var datos = CrearDatos();
        const int totalRegistros = 8;

        _mockRepositorio
            .Setup(r => r.ConsultarCobrosNoRealizadosDesgloceAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 5);

        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.Equal(1, resultado.Pagina);
        Assert.Equal(5, resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaLlamarExportar()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/07/2024");
        var datos = CrearDatos();

        _mockRepositorio
            .Setup(r => r.ConsultarCobrosNoRealizadosDesgloceParaExportarAsync(
                It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Equal(datos, resultado.Datos);
        _mockRepositorio.Verify(
            r => r.ConsultarCobrosNoRealizadosDesgloceParaExportarAsync(
                It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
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
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/07/2024");
        var excepcion = new InvalidOperationException("db");

        _mockRepositorio
            .Setup(r => r.ConsultarCobrosNoRealizadosDesgloceAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 10));

        Assert.Contains("Error al consultar liquidación cobros no realizados desglose", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    private static List<LiquidacionCobrosNoRealizadosDesgloceItemDto> CrearDatos()
    {
        return
        [
            new LiquidacionCobrosNoRealizadosDesgloceItemDto
            {
                Anio = null,
                Id = 7,
                Fecha = "Julio",
                Cantidad = 12
            }
        ];
    }
}
