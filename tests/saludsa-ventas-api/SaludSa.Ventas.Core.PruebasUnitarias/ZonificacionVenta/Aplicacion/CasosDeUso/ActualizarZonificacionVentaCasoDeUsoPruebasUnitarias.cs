using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Puertos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.ZonificacionVenta.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para el caso de uso de actualización de zonificación de venta.
/// </summary>
public class ActualizarZonificacionVentaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IZonificacionVentaRepositorio> _mockRepositorio;
    private readonly Mock<IProveedorContextoPerfilZonificacionVentaPort> _mockProveedorPerfil;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ActualizarZonificacionVentaCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa las dependencias y el caso de uso bajo prueba.
    /// </summary>
    public ActualizarZonificacionVentaCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IZonificacionVentaRepositorio>();
        _mockProveedorPerfil = new Mock<IProveedorContextoPerfilZonificacionVentaPort>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockProveedorPerfil
            .Setup(p => p.ObtenerParaUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContextoPerfilZonificacionVenta(null, null));
        _casoDeUso = new ActualizarZonificacionVentaCasoDeUso(
            _mockRepositorio.Object,
            _mockProveedorPerfil.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarZonificacionVentaCasoDeUso(_mockRepositorio.Object, _mockProveedorPerfil.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConProveedorNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarZonificacionVentaCasoDeUso(_mockRepositorio.Object, null!, _mockLogger.Object));
        Assert.Equal("proveedorContextoPerfil", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConCambioDeLugar_DeberiaCerrarVigenciaYRegistrarNueva()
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
        var nuevoIdLugar = Guid.NewGuid();
        var request = new ActualizarZonificacionVentaRequest(IdLugar: nuevoIdLugar);
        var idNueva = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zonificacion);
        _mockRepositorio
            .Setup(r => r.CerrarVigenciaYRegistrarNuevaPorCambioEsquemaAsync(
                zonificacion,
                It.Is<CambioEsquemaZonificacionVentaParametros>(p =>
                    p.NuevoIdLugar == nuevoIdLugar
                    && p.NuevoIdUsuario == zonificacion.IdUsuario
                    && p.IdPerfil == null
                    && p.CodigoPerfil == null
                    && p.UsuarioModificacion == "test"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new ZonificacionVentaEntidad
                {
                    IdZonificacionVenta = idNueva,
                    IdLugar = nuevoIdLugar,
                    IdUsuario = zonificacion.IdUsuario,
                    Activo = true,
                    FechaModificacion = DateTime.UtcNow
                });

        var resultado = await _casoDeUso.EjecutarAsync(id, request, Guid.NewGuid(), "test");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal(idNueva, resultado.Valor!.IdZonificacionVenta);
        Assert.True(resultado.Valor.ReemplazoPorCambioEsquema);
        _mockRepositorio.Verify(
            r => r.CerrarVigenciaYRegistrarNuevaPorCambioEsquemaAsync(
                zonificacion,
                It.Is<CambioEsquemaZonificacionVentaParametros>(p =>
                    p.NuevoIdLugar == nuevoIdLugar
                    && p.NuevoIdUsuario == zonificacion.IdUsuario
                    && p.UsuarioModificacion == "test"),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _mockRepositorio.Verify(
            r => r.ActualizarAsync(It.IsAny<ZonificacionVentaEntidad>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConZonificacionInexistente_DeberiaRetornarFallo()
    {
        var id = Guid.NewGuid();
        var request = new ActualizarZonificacionVentaRequest(IdLugar: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ZonificacionVentaEntidad?)null);

        var resultado = await _casoDeUso.EjecutarAsync(id, request, Guid.NewGuid(), "test");

        Assert.True(resultado.EsFallido);
    }

    [Fact]
    public async Task EjecutarAsync_ConActualizacionParcialUsuario_DeberiaUsarCierreYAlta()
    {
        var id = Guid.NewGuid();
        var idLugarOriginal = Guid.NewGuid();
        var zonificacion = new ZonificacionVentaEntidad
        {
            IdZonificacionVenta = id,
            IdLugar = idLugarOriginal,
            IdUsuario = Guid.NewGuid(),
            Activo = true,
            IdCompania = Guid.NewGuid()
        };
        var nuevoIdUsuario = Guid.NewGuid();
        var request = new ActualizarZonificacionVentaRequest(IdUsuario: nuevoIdUsuario);
        var idNueva = Guid.NewGuid();

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zonificacion);
        _mockRepositorio
            .Setup(r => r.CerrarVigenciaYRegistrarNuevaPorCambioEsquemaAsync(
                zonificacion,
                It.Is<CambioEsquemaZonificacionVentaParametros>(p =>
                    p.NuevoIdLugar == idLugarOriginal
                    && p.NuevoIdUsuario == nuevoIdUsuario
                    && p.UsuarioModificacion == "test"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new ZonificacionVentaEntidad
                {
                    IdZonificacionVenta = idNueva,
                    IdLugar = idLugarOriginal,
                    IdUsuario = nuevoIdUsuario,
                    Activo = true,
                    FechaModificacion = DateTime.UtcNow
                });

        var resultado = await _casoDeUso.EjecutarAsync(id, request, Guid.NewGuid(), "test");

        Assert.True(resultado.EsExitoso);
        Assert.Equal(idNueva, resultado.Valor!.IdZonificacionVenta);
        Assert.Equal(nuevoIdUsuario, resultado.Valor.IdUsuario);
    }

    [Fact]
    public async Task EjecutarAsync_SoloCambioActivo_DeberiaActualizarEnSitio()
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
        var request = new ActualizarZonificacionVentaRequest(Activo: false);

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zonificacion);
        _mockRepositorio
            .Setup(r => r.ActualizarAsync(It.IsAny<ZonificacionVentaEntidad>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ZonificacionVentaEntidad z, CancellationToken _) => z);

        var resultado = await _casoDeUso.EjecutarAsync(id, request, Guid.NewGuid(), "test");

        Assert.True(resultado.EsExitoso);
        Assert.False(zonificacion.Activo);
        _mockRepositorio.Verify(
            r => r.CerrarVigenciaYRegistrarNuevaPorCambioEsquemaAsync(
                It.IsAny<ZonificacionVentaEntidad>(),
                It.IsAny<CambioEsquemaZonificacionVentaParametros>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioLanzaExcepcion_DeberiaRetornarFallo()
    {
        var id = Guid.NewGuid();
        var request = new ActualizarZonificacionVentaRequest(IdLugar: Guid.NewGuid());

        _mockRepositorio
            .Setup(r => r.ObtenerPorIdConTrackingAsync(id, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _casoDeUso.EjecutarAsync(id, request, Guid.NewGuid(), "test");

        Assert.True(resultado.EsFallido);
        _mockLogger.Verify(
            l => l.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
