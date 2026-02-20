using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para el caso de uso de obtención de zonificaciones por usuario.
/// </summary>
public class ObtenerZonificacionesPorUsuarioCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IZonificacionVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerZonificacionesPorUsuarioCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa las dependencias y el caso de uso bajo prueba.
    /// </summary>
    public ObtenerZonificacionesPorUsuarioCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IZonificacionVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerZonificacionesPorUsuarioCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerZonificacionesPorUsuarioCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConZonificaciones_DeberiaRetornarListaExitosa()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var zonificaciones = new List<ZonificacionVentaEntidad>
        {
            new()
            {
                IdZonificacionVenta = Guid.NewGuid(),
                IdLugar = Guid.NewGuid(),
                IdUsuario = idUsuario,
                Activo = true,
                IdCompania = idCompania
            },
            new()
            {
                IdZonificacionVenta = Guid.NewGuid(),
                IdLugar = Guid.NewGuid(),
                IdUsuario = idUsuario,
                Activo = true,
                IdCompania = idCompania
            }
        };

        _mockRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(idUsuario, idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zonificaciones);

        var resultado = await _casoDeUso.EjecutarAsync(idUsuario, idCompania);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(2, resultado.Valor!.Count);
    }

    [Fact]
    public async Task EjecutarAsync_SinZonificaciones_DeberiaRetornarListaVacia()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(idUsuario, idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ZonificacionVentaEntidad>());

        var resultado = await _casoDeUso.EjecutarAsync(idUsuario, idCompania);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Empty(resultado.Valor!);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioLanzaExcepcion_DeberiaRetornarFallo()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(idUsuario, idCompania, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(idUsuario, idCompania);

        Assert.True(resultado.EsFallido);
        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
