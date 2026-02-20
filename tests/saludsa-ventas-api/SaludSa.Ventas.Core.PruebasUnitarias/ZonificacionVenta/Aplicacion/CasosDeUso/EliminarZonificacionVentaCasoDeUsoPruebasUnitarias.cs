using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para el caso de uso de eliminación de zonificación de venta.
/// </summary>
public class EliminarZonificacionVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IZonificacionVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly EliminarZonificacionVentaCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa las dependencias y el caso de uso bajo prueba.
    /// </summary>
    public EliminarZonificacionVentaCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IZonificacionVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new EliminarZonificacionVentaCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EliminarZonificacionVentaCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConZonificacionExistente_DeberiaRetornarExito()
    {
        var id = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.EliminarAsync(id, "test", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var resultado = await _casoDeUso.EjecutarAsync(id, "test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.True(resultado.Valor!.Eliminado);
        Assert.Equal(id, resultado.Valor.IdZonificacionVenta);
    }

    [Fact]
    public async Task EjecutarAsync_ConZonificacionInexistente_DeberiaRetornarFallo()
    {
        var id = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.EliminarAsync(id, "test", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var resultado = await _casoDeUso.EjecutarAsync(id, "test");

        Assert.True(resultado.EsFallido);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioLanzaExcepcion_DeberiaRetornarFallo()
    {
        var id = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.EliminarAsync(id, "test", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(id, "test");

        Assert.True(resultado.EsFallido);
        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
