using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para ConsultarMetricasVentasCasoDeUso.
/// </summary>
public class ConsultarMetricasVentasCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarMetricasVentasCasoDeUso _casoDeUso;

    public ConsultarMetricasVentasCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarMetricasVentasCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarMetricasVentasCasoDeUso(null!, _mockLogger.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarMetricasVentasCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DeberiaRetornarMetricas()
    {
        var idVendedor = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasAsync(
                idVendedor,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        var resultado = await _casoDeUso.EjecutarAsync(idVendedor);

        Assert.NotNull(resultado);
        Assert.Equal(5, resultado.VentasDelDia);
        Assert.Equal(5, resultado.VentasDeLaSemana);
        Assert.Equal(5, resultado.VentasDelMes);
        Assert.Equal(30, resultado.MetaMensual);
    }

    [Fact]
    public async Task EjecutarAsync_SinVentas_DeberiaRetornarCeroEnMetricas()
    {
        var idVendedor = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasAsync(
                idVendedor,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var resultado = await _casoDeUso.EjecutarAsync(idVendedor);

        Assert.NotNull(resultado);
        Assert.Equal(0, resultado.VentasDelDia);
        Assert.Equal(0, resultado.VentasDeLaSemana);
        Assert.Equal(0, resultado.VentasDelMes);
        Assert.Equal(30, resultado.MetaMensual);
    }

    [Fact]
    public async Task EjecutarAsync_ConDiferentesConteos_DeberiaRetornarMetricasCorrectas()
    {
        var idVendedor = Guid.NewGuid();
        var llamadaNumero = 0;

        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasAsync(
                idVendedor,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                llamadaNumero++;
                return llamadaNumero switch
                {
                    1 => 2,
                    2 => 10,
                    3 => 25,
                    _ => 0
                };
            });

        var resultado = await _casoDeUso.EjecutarAsync(idVendedor);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.VentasDelDia);
        Assert.Equal(10, resultado.VentasDeLaSemana);
        Assert.Equal(25, resultado.VentasDelMes);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaRegistrarErrorYRelanzar()
    {
        var idVendedor = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasAsync(
                idVendedor,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(idVendedor));

        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaLlamarRepositorioTresVeces()
    {
        var idVendedor = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.ContarVentasCompletadasAsync(
                idVendedor,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        await _casoDeUso.EjecutarAsync(idVendedor);

        _mockRepositorio.Verify(
            r => r.ContarVentasCompletadasAsync(
                idVendedor,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()),
            Times.Exactly(3));
    }
}
