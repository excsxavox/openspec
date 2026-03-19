using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso"/>.
/// </summary>
public class ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILiquidacionPagosMensualesPrimerPagoDesgloseRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso _casoDeUso;

    public ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ILiquidacionPagosMensualesPrimerPagoDesgloseRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionPagosMensualesPrimerPagoDesgloseCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("2024-07-31", "2024-07-01");
        var datos = CrearDatos();
        const int totalRegistros = 20;

        _mockRepositorio
            .Setup(r => r.ConsultarPagosMensualesPrimerPagoDesgloseAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, 2, 5);

        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.Equal(2, resultado.Pagina);
        Assert.Equal(5, resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaLlamarExportar()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("2024-07-31");
        var datos = CrearDatos();

        _mockRepositorio
            .Setup(r => r.ConsultarPagosMensualesPrimerPagoDesgloseParaExportarAsync(
                It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Equal(datos, resultado.Datos);
        Assert.Null(resultado.Pagina);
        _mockRepositorio.Verify(
            r => r.ConsultarPagosMensualesPrimerPagoDesgloseParaExportarAsync(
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
        var request = new LiquidacionTotalesCabeceraConsultaRequest("2024-07-31");
        var excepcion = new InvalidOperationException("db");

        _mockRepositorio
            .Setup(r => r.ConsultarPagosMensualesPrimerPagoDesgloseAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 10));

        Assert.Contains("Error al consultar liquidación pagos mensuales primer pago desglose", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    private static List<LiquidacionPagosMensualesPrimerPagoDesgloseItemDto> CrearDatos()
    {
        return
        [
            new LiquidacionPagosMensualesPrimerPagoDesgloseItemDto
            {
                IdEmpresa = 42,
                IdProducto = 1,
                IdGrupoProducto = 10,
                IdPlanProducto = 156,
                IdPlanDetalle = 1,
                Mes = 7,
                Anio = 2024,
                MesLetras = "Julio",
                Cantidad = 3
            }
        ];
    }
}
