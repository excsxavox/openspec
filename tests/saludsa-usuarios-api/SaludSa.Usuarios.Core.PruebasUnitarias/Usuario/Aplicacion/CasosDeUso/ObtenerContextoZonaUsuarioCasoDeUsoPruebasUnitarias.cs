using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerContextoZonaUsuarioCasoDeUso"/>.
/// </summary>
public class ObtenerContextoZonaUsuarioCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IUsuarioZonaRepositorio> _mockUsuarioZonaRepositorio;
    private readonly Mock<IJerarquiaZonaRepositorio> _mockJerarquiaZonaRepositorio;
    private readonly Mock<ILogger<ObtenerContextoZonaUsuarioCasoDeUso>> _mockLogger;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerContextoZonaUsuarioCasoDeUsoPruebasUnitarias()
    {
        _mockUsuarioZonaRepositorio = new Mock<IUsuarioZonaRepositorio>();
        _mockJerarquiaZonaRepositorio = new Mock<IJerarquiaZonaRepositorio>();
        _mockLogger = new Mock<ILogger<ObtenerContextoZonaUsuarioCasoDeUso>>();
        _mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(false);
    }

    private ObtenerContextoZonaUsuarioCasoDeUso CrearCasoDeUso() =>
        new(
            _mockUsuarioZonaRepositorio.Object,
            _mockJerarquiaZonaRepositorio.Object,
            _mockLogger.Object);

    #region Constructor

    [Fact]
    public void Constructor_ConUsuarioZonaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerContextoZonaUsuarioCasoDeUso(null!, _mockJerarquiaZonaRepositorio.Object, _mockLogger.Object));

        Assert.Equal("usuarioZonaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConJerarquiaZonaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerContextoZonaUsuarioCasoDeUso(_mockUsuarioZonaRepositorio.Object, null!, _mockLogger.Object));

        Assert.Equal("jerarquiaZonaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerContextoZonaUsuarioCasoDeUso(_mockUsuarioZonaRepositorio.Object, _mockJerarquiaZonaRepositorio.Object, null!));

        Assert.Equal("logger", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync - IdUsuario vacío

    [Fact]
    public async Task EjecutarAsync_ConIdUsuarioVacio_DeberiaRetornarContextoUltimoNivelSinZona()
    {
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(Guid.Empty);

        Assert.NotNull(resultado);
        Assert.Equal(Guid.Empty, resultado.IdZona);
        Assert.True(resultado.EsUltimoNivel);
        Assert.Empty(resultado.IdsZonasVisibles);
        _mockUsuarioZonaRepositorio.Verify(
            r => r.ObtenerPorUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion

    #region EjecutarAsync - Usuario sin zona

    [Fact]
    public async Task EjecutarAsync_CuandoUsuarioNoTieneZona_DeberiaRetornarContextoUltimoNivelSinZona()
    {
        var idUsuario = Guid.NewGuid();
        _mockUsuarioZonaRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UsuarioZona?)null);

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(idUsuario);

        Assert.NotNull(resultado);
        Assert.Equal(Guid.Empty, resultado.IdZona);
        Assert.True(resultado.EsUltimoNivel);
        Assert.Empty(resultado.IdsZonasVisibles);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoUsuarioNoTieneZonaYLogDebugHabilitado_DeberiaRegistrarLog()
    {
        var idUsuario = Guid.NewGuid();
        _mockUsuarioZonaRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UsuarioZona?)null);
        _mockLogger.Setup(l => l.IsEnabled(LogLevel.Debug)).Returns(true);

        var casoDeUso = CrearCasoDeUso();
        await casoDeUso.EjecutarAsync(idUsuario);

        _mockLogger.Verify(
            l => l.Log(
                LogLevel.Debug,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("no tiene zona asignada")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region EjecutarAsync - Usuario con zona, último nivel (sin hijos)

    [Fact]
    public async Task EjecutarAsync_CuandoUsuarioTieneZonaYSinHijos_DeberiaRetornarUltimoNivelConSoloSuZona()
    {
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var usuarioZona = CrearUsuarioZona(idUsuario, idZona);
        _mockUsuarioZonaRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioZona);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona>());

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(idUsuario);

        Assert.NotNull(resultado);
        Assert.Equal(idZona, resultado.IdZona);
        Assert.True(resultado.EsUltimoNivel);
        Assert.Single(resultado.IdsZonasVisibles);
        Assert.Equal(idZona, resultado.IdsZonasVisibles[0]);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoUsuarioTieneZonaYHijosNull_DeberiaRetornarUltimoNivelConSoloSuZona()
    {
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var usuarioZona = CrearUsuarioZona(idUsuario, idZona);
        _mockUsuarioZonaRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioZona);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<JerarquiaZona>?)null!);

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(idUsuario);

        Assert.NotNull(resultado);
        Assert.Equal(idZona, resultado.IdZona);
        Assert.True(resultado.EsUltimoNivel);
        Assert.Single(resultado.IdsZonasVisibles);
        Assert.Equal(idZona, resultado.IdsZonasVisibles[0]);
    }

    #endregion

    #region EjecutarAsync - Usuario con zona y hijos (no último nivel)

    [Fact]
    public async Task EjecutarAsync_CuandoUsuarioTieneZonaConHijos_DeberiaRetornarNoUltimoNivelConZonaYHijos()
    {
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var hijo1 = CrearJerarquiaZona(idZona);
        var hijo2 = CrearJerarquiaZona(idZona);
        var usuarioZona = CrearUsuarioZona(idUsuario, idZona);
        _mockUsuarioZonaRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioZona);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona> { hijo1, hijo2 });
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(hijo1.IdZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona>());
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(hijo2.IdZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona>());

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(idUsuario);

        Assert.NotNull(resultado);
        Assert.Equal(idZona, resultado.IdZona);
        Assert.False(resultado.EsUltimoNivel);
        Assert.Equal(3, resultado.IdsZonasVisibles.Count);
        Assert.Contains(idZona, resultado.IdsZonasVisibles);
        Assert.Contains(hijo1.IdZona, resultado.IdsZonasVisibles);
        Assert.Contains(hijo2.IdZona, resultado.IdsZonasVisibles);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoZonaTieneHijosConSubhijos_DeberiaIncluirTodosRecursivamente()
    {
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var hijo1 = CrearJerarquiaZona(idZona);
        var nieto = CrearJerarquiaZona(hijo1.IdZona);
        var usuarioZona = CrearUsuarioZona(idUsuario, idZona);
        _mockUsuarioZonaRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioZona);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona> { hijo1 });
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(hijo1.IdZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona> { nieto });
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(nieto.IdZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona>());

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(idUsuario);

        Assert.NotNull(resultado);
        Assert.Equal(idZona, resultado.IdZona);
        Assert.False(resultado.EsUltimoNivel);
        Assert.Equal(3, resultado.IdsZonasVisibles.Count);
        Assert.Contains(idZona, resultado.IdsZonasVisibles);
        Assert.Contains(hijo1.IdZona, resultado.IdsZonasVisibles);
        Assert.Contains(nieto.IdZona, resultado.IdsZonasVisibles);
    }

    #endregion

    #region CancellationToken

    [Fact]
    public async Task EjecutarAsync_RespetandoCancellationToken_DeberiaPasarTokenALosRepositorios()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var idUsuario = Guid.NewGuid();
        var usuarioZona = CrearUsuarioZona(idUsuario, Guid.NewGuid());
        _mockUsuarioZonaRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(idUsuario, token))
            .ReturnsAsync(usuarioZona);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(usuarioZona.IdZona, token))
            .ReturnsAsync(new List<JerarquiaZona>());

        var casoDeUso = CrearCasoDeUso();
        await casoDeUso.EjecutarAsync(idUsuario, token);

        _mockUsuarioZonaRepositorio.Verify(
            r => r.ObtenerPorUsuarioAsync(idUsuario, token),
            Times.Once);
        _mockJerarquiaZonaRepositorio.Verify(
            r => r.ObtenerHijosAsync(usuarioZona.IdZona, token),
            Times.Once);
    }

    #endregion

    private static UsuarioZona CrearUsuarioZona(Guid idUsuario, Guid idZona) =>
        new(idUsuario, idZona, "usuario-test");

    private static JerarquiaZona CrearJerarquiaZona(Guid? idZonaPadre)
    {
        var idCompania = Guid.NewGuid();
        return new JerarquiaZona(
            idCompania,
            idZonaPadre,
            "ZONA",
            "Zona prueba",
            "/raiz/1",
            1,
            "usuario-test");
    }
}
