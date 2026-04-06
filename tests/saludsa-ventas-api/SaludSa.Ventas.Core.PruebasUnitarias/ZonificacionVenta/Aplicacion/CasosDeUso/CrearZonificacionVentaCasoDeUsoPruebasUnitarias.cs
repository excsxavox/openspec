using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Puertos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para el caso de uso de creación de zonificación de venta.
/// </summary>
public class CrearZonificacionVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IZonificacionVentaRepositorio> _mockRepositorio;
    private readonly Mock<IProveedorContextoPerfilZonificacionVentaPort> _mockProveedorPerfil;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly CrearZonificacionVentaCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa las dependencias y el caso de uso bajo prueba.
    /// </summary>
    public CrearZonificacionVentaCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IZonificacionVentaRepositorio>();
        _mockProveedorPerfil = new Mock<IProveedorContextoPerfilZonificacionVentaPort>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockProveedorPerfil
            .Setup(p => p.ObtenerParaUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContextoPerfilZonificacionVenta(null, null));
        _casoDeUso = new CrearZonificacionVentaCasoDeUso(
            _mockRepositorio.Object,
            _mockProveedorPerfil.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearZonificacionVentaCasoDeUso(_mockRepositorio.Object, _mockProveedorPerfil.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConProveedorNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearZonificacionVentaCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("proveedorContextoPerfil", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DeberiaRetornarExito()
    {
        var request = new CrearZonificacionVentaRequest(
            IdLugar: Guid.NewGuid(),
            IdUsuario: Guid.NewGuid());
        var idCompania = Guid.NewGuid();
        var idActor = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.CrearAsync(
                It.IsAny<ZonificacionVentaEntidad>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ZonificacionVentaEntidad z, CancellationToken _) => z);

        var resultado = await _casoDeUso.EjecutarAsync(request, idCompania, idActor, "test", CancellationToken.None);

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(request.IdLugar, resultado.Valor!.IdLugar);
        Assert.Equal(request.IdUsuario, resultado.Valor.IdUsuario);
        Assert.Equal(idCompania, resultado.Valor.IdCompania);
        Assert.True(resultado.Valor.Activo);
    }

    [Fact]
    public async Task EjecutarAsync_ConDatosValidos_DeberiaLlamarRepositorio()
    {
        var request = new CrearZonificacionVentaRequest(
            IdLugar: Guid.NewGuid(),
            IdUsuario: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.CrearAsync(
                It.IsAny<ZonificacionVentaEntidad>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ZonificacionVentaEntidad z, CancellationToken _) => z);

        await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), Guid.NewGuid(), "test", CancellationToken.None);

        _mockRepositorio.Verify(
            r => r.CrearAsync(It.IsAny<ZonificacionVentaEntidad>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioLanzaExcepcion_DeberiaRetornarFallo()
    {
        var request = new CrearZonificacionVentaRequest(
            IdLugar: Guid.NewGuid(),
            IdUsuario: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.CrearAsync(
                It.IsAny<ZonificacionVentaEntidad>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), Guid.NewGuid(), "test", CancellationToken.None);

        Assert.True(resultado.EsFallido);
        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionConInnerException_DeberiaRegistrarErrorCompleto()
    {
        var request = new CrearZonificacionVentaRequest(
            IdLugar: Guid.NewGuid(),
            IdUsuario: Guid.NewGuid());

        var innerEx = new Exception("Error interno");
        var ex = new InvalidOperationException("Error externo", innerEx);

        _mockRepositorio
            .Setup(r => r.CrearAsync(
                It.IsAny<ZonificacionVentaEntidad>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(ex);

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid(), Guid.NewGuid(), "test", CancellationToken.None);

        Assert.True(resultado.EsFallido);
        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
