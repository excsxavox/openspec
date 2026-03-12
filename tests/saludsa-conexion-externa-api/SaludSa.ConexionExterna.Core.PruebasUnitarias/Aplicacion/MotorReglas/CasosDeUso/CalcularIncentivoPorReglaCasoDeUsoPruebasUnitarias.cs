using Moq;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.CasosDeUso;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.MotorReglas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="CalcularIncentivoPorReglaCasoDeUso"/>.
/// </summary>
public class CalcularIncentivoPorReglaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IMotorReglasCliente> _mockMotorReglasCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly CalcularIncentivoPorReglaCasoDeUso _casoDeUso;

    public CalcularIncentivoPorReglaCasoDeUsoPruebasUnitarias()
    {
        _mockMotorReglasCliente = new Mock<IMotorReglasCliente>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new CalcularIncentivoPorReglaCasoDeUso(_mockMotorReglasCliente.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConMotorReglasClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CalcularIncentivoPorReglaCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("motorReglasCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CalcularIncentivoPorReglaCasoDeUso(_mockMotorReglasCliente.Object, null!));
        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConSolicitudNull_DeberiaLanzarArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _casoDeUso.EjecutarAsync(null!, CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_ConSolicitudValida_DeberiaDevolverRespuestaDelCliente()
    {
        var solicitud = new CalcularIncentivoReglaRequest
        {
            ParametrosRegla = new Dictionary<string, object?> { ["ventas"] = 100m },
            XStageCode = "STG1",
            XPlan = "PLAN1"
        };

        var respuestaEsperada = new CalcularIncentivoReglaRespuesta
        {
            Incentivo = 42.5m,
            ResultadoJson = "{\"incentivo\": 42.5}"
        };

        _mockMotorReglasCliente
            .Setup(c => c.CalcularAsync(It.IsAny<CalcularIncentivoReglaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaEsperada);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(42.5m, resultado.Incentivo);
        Assert.Equal("{\"incentivo\": 42.5}", resultado.ResultadoJson);
        _mockMotorReglasCliente.Verify(
            c => c.CalcularAsync(solicitud, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConParametrosReglaVacios_DeberiaLlamarAlClienteYDevolverRespuesta()
    {
        var solicitud = new CalcularIncentivoReglaRequest { ParametrosRegla = new Dictionary<string, object?>() };
        var respuesta = new CalcularIncentivoReglaRespuesta { Incentivo = 0, ResultadoJson = "{}" };

        _mockMotorReglasCliente
            .Setup(c => c.CalcularAsync(It.IsAny<CalcularIncentivoReglaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud, CancellationToken.None);

        Assert.Equal(0, resultado.Incentivo);
        Assert.Equal("{}", resultado.ResultadoJson);
    }
}
