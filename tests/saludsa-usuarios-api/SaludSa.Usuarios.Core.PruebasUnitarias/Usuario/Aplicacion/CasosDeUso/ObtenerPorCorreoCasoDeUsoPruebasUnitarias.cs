using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using Entidades = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerPorCorreoCasoDeUso"/>.
/// </summary>
public class ObtenerPorCorreoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio;
    private readonly ObtenerPorCorreoCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerPorCorreoCasoDeUsoPruebasUnitarias()
    {
        _mockUsuarioRepositorio = new Mock<IUsuarioRepositorio>();
        _casoDeUso = new ObtenerPorCorreoCasoDeUso(_mockUsuarioRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConUsuarioRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerPorCorreoCasoDeUso(null!));

        Assert.Equal("usuarioRepositorio", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConUsuarioNoEncontrado_DeberiaLanzarUsuarioNoEncontradoException()
    {
        var solicitud = new ObtenerPorCorreoSolicitud("noexiste@test.com");
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorCorreoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Usuario?)null);

        var ex = await Assert.ThrowsAsync<UsuarioNoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(solicitud));

        Assert.Contains("noexiste@test.com", ex.Message);
        _mockUsuarioRepositorio.Verify(
            r => r.ObtenerPorCorreoAsync("noexiste@test.com", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConUsuarioInactivo_DeberiaLanzarValidacionDominioException()
    {
        var correo = "inactivo@test.com";
        var solicitud = new ObtenerPorCorreoSolicitud(correo);
        var usuario = CrearUsuarioActivo(correo);
        usuario.Desactivar("sistema");
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorCorreoAsync(correo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud));

        Assert.Contains("no está activo", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarUsuarioRespuesta()
    {
        var correo = "activo@test.com";
        var solicitud = new ObtenerPorCorreoSolicitud("  " + correo + "  ");
        var usuario = CrearUsuarioActivo(correo);
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorCorreoAsync(correo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.Equal(usuario.IdUsuario, resultado.IdUsuario);
        Assert.Equal(usuario.Correo, resultado.Correo);
        Assert.Equal(usuario.Nombre, resultado.Nombre);
        Assert.Equal(usuario.Apellido, resultado.Apellido);
        Assert.Equal(usuario.NombreCompleto, resultado.NombreCompleto);
        Assert.Equal(usuario.NombreUsuario, resultado.NombreUsuario);
        Assert.Equal(usuario.Documento, resultado.Identificacion);
        Assert.Equal(usuario.Tipo, resultado.Tipo);
        Assert.Equal(usuario.IdCompania, resultado.IdCompania);
        Assert.True(resultado.Activo);
        Assert.Empty(resultado.Lugares);
        Assert.Null(resultado.ZonaJerarquia);
        _mockUsuarioRepositorio.Verify(
            r => r.ObtenerPorCorreoAsync(correo, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaPropagarla()
    {
        var solicitud = new ObtenerPorCorreoSolicitud("test@test.com");
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorCorreoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de BD"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(solicitud));
    }

    [Fact]
    public async Task EjecutarAsync_RespetandoCancellationToken_DeberiaPasarTokenAlRepositorio()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var solicitud = new ObtenerPorCorreoSolicitud("test@test.com");
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorCorreoAsync("test@test.com", token))
            .ReturnsAsync((Entidades.Usuario?)null);

        await Assert.ThrowsAsync<UsuarioNoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, token));

        _mockUsuarioRepositorio.Verify(
            r => r.ObtenerPorCorreoAsync("test@test.com", token),
            Times.Once);
    }

    private static Entidades.Usuario CrearUsuarioActivo(string correo)
    {
        var idCompania = Guid.NewGuid();
        var usuario = new Entidades.Usuario(
            correo,
            "Nombre",
            "Apellido",
            Entidades.TipoUsuario.Interno,
            idCompania);
        return usuario;
    }
}
