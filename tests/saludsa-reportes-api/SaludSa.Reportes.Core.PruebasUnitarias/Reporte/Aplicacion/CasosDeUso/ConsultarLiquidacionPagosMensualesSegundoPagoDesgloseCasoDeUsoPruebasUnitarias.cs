using Moq;
using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUso"/>.
/// </summary>
public class ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILiquidacionPagosMensualesSegundoPagoDesgloseRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUso _casoDeUso;

    public ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<ILiquidacionPagosMensualesSegundoPagoDesgloseRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUso(_mockRepositorio.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarLiquidacionPagosMensualesSegundoPagoDesgloseCasoDeUso(_mockRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("2024-07-31", "2024-07-01");
        var datos = CrearDatos();
        const int totalRegistros = 15;

        _mockRepositorio
            .Setup(r => r.ConsultarPagosMensualesSegundoPagoDesgloseAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 10);

        Assert.Equal(datos, resultado.Datos);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaLlamarExportar()
    {
        var request = new LiquidacionTotalesCabeceraConsultaRequest("2024-07-31");
        var datos = CrearDatos();

        _mockRepositorio
            .Setup(r => r.ConsultarPagosMensualesSegundoPagoDesgloseParaExportarAsync(
                It.IsAny<LiquidacionTotalesCabeceraExportarRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(datos);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Equal(datos, resultado.Datos);
        _mockRepositorio.Verify(
            r => r.ConsultarPagosMensualesSegundoPagoDesgloseParaExportarAsync(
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
            .Setup(r => r.ConsultarPagosMensualesSegundoPagoDesgloseAsync(
                It.IsAny<LiquidacionTotalesCabeceraConsultaRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            _casoDeUso.EjecutarAsync(request, 1, 10));

        Assert.Contains("Error al consultar liquidación pagos mensuales segundo pago desglose", ex.Message);
        Assert.Equal(excepcion, ex.InnerException);
    }

    private static List<LiquidacionPagosMensualesSegundoPagoDesgloseItemDto> CrearDatos()
    {
        return
        [
            new LiquidacionPagosMensualesSegundoPagoDesgloseItemDto
            {
                IdEmpresa = 42,
                IdPlanProducto = 156,
                Mes = 7,
                Anio = 2024,
                MesLetras = "Julio",
                Cantidad = 2
            }
        ];
    }
}
