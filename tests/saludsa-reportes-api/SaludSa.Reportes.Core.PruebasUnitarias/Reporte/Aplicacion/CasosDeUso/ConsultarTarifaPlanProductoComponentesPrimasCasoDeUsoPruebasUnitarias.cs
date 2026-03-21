using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarTarifaPlanProductoComponentesPrimasCasoDeUso"/>.
/// </summary>
public class ConsultarTarifaPlanProductoComponentesPrimasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ITarifaPlanProductoComponentesPrimasRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarTarifaPlanProductoComponentesPrimasCasoDeUso _casoDeUso;

    public ConsultarTarifaPlanProductoComponentesPrimasCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ITarifaPlanProductoComponentesPrimasRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarTarifaPlanProductoComponentesPrimasCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarTarifaPlanProductoComponentesPrimasCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarTarifaPlanProductoComponentesPrimasCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("31/07/2024", "01/07/2024");
        var datos = CrearDatos();

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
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
            .Setup(r => r.ConsultarParaExportarAsync(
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
            .Setup(r => r.ConsultarAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 10));

        Assert.Contains("Error al consultar tarifa plan producto componentes primas", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    private static List<TarifaPlanProductoComponentesPrimasItemDto> CrearDatos()
    {
        return
        [
            new TarifaPlanProductoComponentesPrimasItemDto
            {
                NombreEmpresaComponente = "Empresa",
                CmpComponenteTarifa = "Prima",
                CmpPorcentaje = 10.5m,
                TotalDebe = 100m,
                TotalHaber = 20m,
                Total = 80m,
                CmpEsPrincipal = 0,
                PrimaTotal = 500m,
                PrimaNeta = 400m
            }
        ];
    }
}
