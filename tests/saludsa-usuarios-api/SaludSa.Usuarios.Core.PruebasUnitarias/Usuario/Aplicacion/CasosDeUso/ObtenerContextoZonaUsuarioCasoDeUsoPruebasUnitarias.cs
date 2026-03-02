using System.Reflection;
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
    private readonly Mock<IJerarquiaZonaRepositorio> _mockJerarquiaZonaRepositorio;
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio;
    private readonly Mock<ICompaniaNegocioRepositorio> _mockCompaniaNegocioRepositorio;
    private readonly Mock<IUsuarioLugarRepositorio> _mockUsuarioLugarRepositorio;
    private readonly Mock<ILugarRepositorio> _mockLugarRepositorio;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerContextoZonaUsuarioCasoDeUsoPruebasUnitarias()
    {
        _mockJerarquiaZonaRepositorio = new Mock<IJerarquiaZonaRepositorio>();
        _mockUsuarioRepositorio = new Mock<IUsuarioRepositorio>();
        _mockCompaniaNegocioRepositorio = new Mock<ICompaniaNegocioRepositorio>();
        _mockUsuarioLugarRepositorio = new Mock<IUsuarioLugarRepositorio>();
        _mockLugarRepositorio = new Mock<ILugarRepositorio>();
    }

    private ObtenerContextoZonaUsuarioCasoDeUso CrearCasoDeUso() =>
        new(
            _mockJerarquiaZonaRepositorio.Object,
            _mockUsuarioRepositorio.Object,
            _mockCompaniaNegocioRepositorio.Object,
            _mockUsuarioLugarRepositorio.Object,
            _mockLugarRepositorio.Object);

    #region Constructor

    [Fact]
    public void Constructor_ConJerarquiaZonaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerContextoZonaUsuarioCasoDeUso(
                null!,
                _mockUsuarioRepositorio.Object,
                _mockCompaniaNegocioRepositorio.Object,
                _mockUsuarioLugarRepositorio.Object,
                _mockLugarRepositorio.Object));

        Assert.Equal("jerarquiaZonaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConUsuarioRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerContextoZonaUsuarioCasoDeUso(
                _mockJerarquiaZonaRepositorio.Object,
                null!,
                _mockCompaniaNegocioRepositorio.Object,
                _mockUsuarioLugarRepositorio.Object,
                _mockLugarRepositorio.Object));

        Assert.Equal("usuarioRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCompaniaNegocioRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerContextoZonaUsuarioCasoDeUso(
                _mockJerarquiaZonaRepositorio.Object,
                _mockUsuarioRepositorio.Object,
                null!,
                _mockUsuarioLugarRepositorio.Object,
                _mockLugarRepositorio.Object));

        Assert.Equal("companiaNegocioRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConUsuarioLugarRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerContextoZonaUsuarioCasoDeUso(
                _mockJerarquiaZonaRepositorio.Object,
                _mockUsuarioRepositorio.Object,
                _mockCompaniaNegocioRepositorio.Object,
                null!,
                _mockLugarRepositorio.Object));

        Assert.Equal("usuarioLugarRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLugarRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerContextoZonaUsuarioCasoDeUso(
                _mockJerarquiaZonaRepositorio.Object,
                _mockUsuarioRepositorio.Object,
                _mockCompaniaNegocioRepositorio.Object,
                _mockUsuarioLugarRepositorio.Object,
                null!));

        Assert.Equal("lugarRepositorio", ex.ParamName);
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
        _mockUsuarioLugarRepositorio.Verify(
            r => r.ObtenerPorUsuarioSoloActivosAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion

    #region EjecutarAsync - Usuario sin zona

    [Fact]
    public async Task EjecutarAsync_CuandoUsuarioNoTieneZona_DeberiaRetornarContextoUltimoNivelSinZona()
    {
        var idUsuario = Guid.NewGuid();
        _mockUsuarioLugarRepositorio
            .Setup(r => r.ObtenerPorUsuarioSoloActivosAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsuarioLugar>());

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(idUsuario);

        Assert.NotNull(resultado);
        Assert.Equal(Guid.Empty, resultado.IdZona);
        Assert.True(resultado.EsUltimoNivel);
        Assert.Empty(resultado.IdsZonasVisibles);
    }

    #endregion

    #region EjecutarAsync - Usuario con zona, último nivel (sin hijos)

    [Fact]
    public async Task EjecutarAsync_CuandoUsuarioTieneZonaYSinHijos_DeberiaRetornarUltimoNivelConSoloSuZona()
    {
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var usuarioLugar = new UsuarioLugar(idUsuario, idLugar, "test");
        var lugar = CrearLugarConIdZona(idLugar, idZona);
        var zona = CrearJerarquiaZonaConId(idZona, null, 1);

        _mockUsuarioLugarRepositorio
            .Setup(r => r.ObtenerPorUsuarioSoloActivosAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsuarioLugar> { usuarioLugar });
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lugar);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zona);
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
        var idLugar = Guid.NewGuid();
        var usuarioLugar = new UsuarioLugar(idUsuario, idLugar, "test");
        var lugar = CrearLugarConIdZona(idLugar, idZona);
        var zona = CrearJerarquiaZonaConId(idZona, null, 1);

        _mockUsuarioLugarRepositorio
            .Setup(r => r.ObtenerPorUsuarioSoloActivosAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsuarioLugar> { usuarioLugar });
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lugar);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zona);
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
        var idHijo1 = Guid.NewGuid();
        var idHijo2 = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var usuarioLugar = new UsuarioLugar(idUsuario, idLugar, "test");
        var lugar = CrearLugarConIdZona(idLugar, idZona);
        var zona = CrearJerarquiaZonaConId(idZona, null, 1);
        var hijo1 = CrearJerarquiaZonaConId(idHijo1, idZona, 2);
        var hijo2 = CrearJerarquiaZonaConId(idHijo2, idZona, 2);

        _mockUsuarioLugarRepositorio
            .Setup(r => r.ObtenerPorUsuarioSoloActivosAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsuarioLugar> { usuarioLugar });
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lugar);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zona);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona> { hijo1, hijo2 });
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(idHijo1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona>());
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(idHijo2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona>());

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(idUsuario);

        Assert.NotNull(resultado);
        Assert.Equal(idZona, resultado.IdZona);
        Assert.False(resultado.EsUltimoNivel);
        Assert.Equal(3, resultado.IdsZonasVisibles.Count);
        Assert.Contains(idZona, resultado.IdsZonasVisibles);
        Assert.Contains(idHijo1, resultado.IdsZonasVisibles);
        Assert.Contains(idHijo2, resultado.IdsZonasVisibles);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoZonaTieneHijosConSubhijos_DeberiaIncluirTodosRecursivamente()
    {
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idHijo1 = Guid.NewGuid();
        var idNieto = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var usuarioLugar = new UsuarioLugar(idUsuario, idLugar, "test");
        var lugar = CrearLugarConIdZona(idLugar, idZona);
        var zona = CrearJerarquiaZonaConId(idZona, null, 1);
        var hijo1 = CrearJerarquiaZonaConId(idHijo1, idZona, 2);
        var nieto = CrearJerarquiaZonaConId(idNieto, idHijo1, 3);

        _mockUsuarioLugarRepositorio
            .Setup(r => r.ObtenerPorUsuarioSoloActivosAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsuarioLugar> { usuarioLugar });
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idLugar, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lugar);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(zona);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(idZona, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona> { hijo1 });
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(idHijo1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona> { nieto });
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(idNieto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona>());

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(idUsuario);

        Assert.NotNull(resultado);
        Assert.Equal(idZona, resultado.IdZona);
        Assert.False(resultado.EsUltimoNivel);
        Assert.Equal(3, resultado.IdsZonasVisibles.Count);
        Assert.Contains(idZona, resultado.IdsZonasVisibles);
        Assert.Contains(idHijo1, resultado.IdsZonasVisibles);
        Assert.Contains(idNieto, resultado.IdsZonasVisibles);
    }

    #endregion

    #region CancellationToken

    [Fact]
    public async Task EjecutarAsync_RespetandoCancellationToken_DeberiaPasarTokenALosRepositorios()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var usuarioLugar = new UsuarioLugar(idUsuario, idLugar, "test");
        var lugar = CrearLugarConIdZona(idLugar, idZona);
        var zona = CrearJerarquiaZonaConId(idZona, null, 1);

        _mockUsuarioLugarRepositorio
            .Setup(r => r.ObtenerPorUsuarioSoloActivosAsync(idUsuario, token))
            .ReturnsAsync(new List<UsuarioLugar> { usuarioLugar });
        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idLugar, token))
            .ReturnsAsync(lugar);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idZona, token))
            .ReturnsAsync(zona);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerHijosAsync(idZona, token))
            .ReturnsAsync(new List<JerarquiaZona>());

        var casoDeUso = CrearCasoDeUso();
        await casoDeUso.EjecutarAsync(idUsuario, token);

        _mockUsuarioLugarRepositorio.Verify(
            r => r.ObtenerPorUsuarioSoloActivosAsync(idUsuario, token),
            Times.Once);
        _mockLugarRepositorio.Verify(
            r => r.ObtenerPorIdAsync(idLugar, token),
            Times.Once);
        _mockJerarquiaZonaRepositorio.Verify(
            r => r.ObtenerPorIdAsync(idZona, token),
            Times.Once);
        _mockJerarquiaZonaRepositorio.Verify(
            r => r.ObtenerHijosAsync(idZona, token),
            Times.Once);
    }

    #endregion

    /// <summary>
    /// Crea un lugar con IdLugar e IdZona fijos para pruebas (usa reflexión para asignar IdLugar).
    /// </summary>
    private static Lugar CrearLugarConIdZona(Guid idLugar, Guid idZona)
    {
        var idCompania = Guid.NewGuid();
        var lugar = new Lugar(idCompania, idZona, null, "COD", "Lugar test", "test");
        typeof(Lugar).GetProperty("IdLugar", BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(lugar, idLugar);
        return lugar;
    }

    /// <summary>
    /// Crea una jerarquía de zona con IdZona fijo para pruebas (usa reflexión para asignar IdZona).
    /// </summary>
    private static JerarquiaZona CrearJerarquiaZonaConId(Guid idZona, Guid? idZonaPadre, int nivel)
    {
        var idCompania = Guid.NewGuid();
        var zona = new JerarquiaZona(
            idCompania,
            idZonaPadre,
            "ZONA",
            "Zona prueba",
            "/raiz/1",
            nivel,
            "usuario-test");
        typeof(JerarquiaZona).GetProperty("IdZona", BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(zona, idZona);
        return zona;
    }
}
