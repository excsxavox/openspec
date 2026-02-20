using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para el caso de uso de obtención de zonificación de venta por identificador.
/// </summary>
public class ObtenerZonificacionVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IZonificacionVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerZonificacionVentaCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa las dependencias y el caso de uso bajo prueba.
    /// </summary>
    public ObtenerZonificacionVentaCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IZonificacionVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerZonificacionVentaCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerZonificacionVentaCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConZonificacionExistente_DeberiaRetornarExito()
    {
        var id = Guid.NewGuid();
        var zonificacion = new ZonificacionVentaEntidad
        {
            IdZonificacionVenta = id,
            IdLugar = Guid.NewGuid(),
            IdUsuario = Guid.NewGuid(),
            Activo = true,
            IdCompania = Guid.NewGuid()
        };

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zonificacion);

        var resultado = await _casoDeUso.EjecutarAsync(id);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(id, resultado.Valor!.IdZonificacionVenta);
        Assert.Equal(zonificacion.IdLugar, resultado.Valor.IdLugar);
        Assert.Equal(zonificacion.IdUsuario, resultado.Valor.IdUsuario);
    }

    [Fact]
    public async Task EjecutarAsync_ConZonificacionInexistente_DeberiaRetornarFallo()
    {
        var id = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ZonificacionVentaEntidad?)null);

        var resultado = await _casoDeUso.EjecutarAsync(id);

        Assert.True(resultado.EsFallido);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioLanzaExcepcion_DeberiaRetornarFallo()
    {
        var id = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(id);

        Assert.True(resultado.EsFallido);
        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
