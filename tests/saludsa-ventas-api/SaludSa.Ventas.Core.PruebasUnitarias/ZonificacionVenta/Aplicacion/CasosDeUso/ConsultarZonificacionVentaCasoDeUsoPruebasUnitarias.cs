using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para el caso de uso de consulta de zonificaciones de venta.
/// </summary>
public class ConsultarZonificacionVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IZonificacionVentaRepositorio> _mockRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConsultarZonificacionVentaCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa las dependencias y el caso de uso bajo prueba.
    /// </summary>
    public ConsultarZonificacionVentaCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IZonificacionVentaRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarZonificacionVentaCasoDeUso(
            _mockRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarZonificacionVentaCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarResultadoPaginado()
    {
        var request = new ConsultarZonificacionVentaRequest(IdCompania: Guid.NewGuid());
        var zonificaciones = new List<ZonificacionVentaEntidad>
        {
            new()
            {
                IdZonificacionVenta = Guid.NewGuid(),
                IdLugar = Guid.NewGuid(),
                IdUsuario = Guid.NewGuid(),
                Activo = true,
                IdCompania = Guid.NewGuid()
            }
        };

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarZonificacionVentaFiltros>(),
                1, 10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((zonificaciones, 1));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 10);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_DeberiaRetornarTodosLosResultados()
    {
        var request = new ConsultarZonificacionVentaRequest(IdCompania: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarZonificacionVentaFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ZonificacionVentaEntidad>());

        var resultado = await _casoDeUso.EjecutarAsync(request, null, null);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaLlamarConsultarAsync()
    {
        var request = new ConsultarZonificacionVentaRequest(IdCompania: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarZonificacionVentaFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<ZonificacionVentaEntidad>(), 0));

        await _casoDeUso.EjecutarAsync(request, 1, 10);

        _mockRepositorio.Verify(
            r => r.ConsultarAsync(
                It.IsAny<ConsultarZonificacionVentaFiltros>(),
                1, 10,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioLanzaExcepcion_DeberiaRetornarFallo()
    {
        var request = new ConsultarZonificacionVentaRequest(IdCompania: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.ConsultarAsync(
                It.IsAny<ConsultarZonificacionVentaFiltros>(),
                It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, 1, 10);

        Assert.True(resultado.EsFallido);
        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
