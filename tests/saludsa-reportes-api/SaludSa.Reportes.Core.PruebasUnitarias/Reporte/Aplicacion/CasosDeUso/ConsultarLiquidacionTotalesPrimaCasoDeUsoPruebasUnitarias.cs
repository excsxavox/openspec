using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarLiquidacionTotalesPrimaCasoDeUso"/>.
/// </summary>
public class ConsultarLiquidacionTotalesPrimaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILiquidacionTotalesPrimaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarLiquidacionTotalesPrimaCasoDeUso _casoDeUso;

    public ConsultarLiquidacionTotalesPrimaCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ILiquidacionTotalesPrimaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarLiquidacionTotalesPrimaCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionTotalesPrimaCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionTotalesPrimaCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/07/2024", "01/07/2024");
        var datos = CrearDatos();

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionTotalesPrimaAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, datos.Count));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 10);

        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(datos.Count, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarListaCompleta()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/07/2024");
        var datos = CrearDatos();

        _mockRepositorio
            .Setup(r => r.ConsultarLiquidacionTotalesPrimaParaExportarAsync(
                It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Equal(datos, resultado.Datos);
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
            .Setup(r => r.ConsultarLiquidacionTotalesPrimaAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 10));

        Assert.Contains("Error al consultar liquidación totales prima", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    private static List<LiquidacionTotalesPrimaItemDto> CrearDatos()
    {
        return
        [
            new LiquidacionTotalesPrimaItemDto
            {
                Sponsor = "S1",
                Producto = "P1",
                Prima = 100m,
                TotalPrima = 100m,
                TotalPagado = 50m
            }
        ];
    }
}
