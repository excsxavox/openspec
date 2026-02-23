using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using Entidades = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="CambiarEstadoUsuarioCasoDeUso"/>.
/// </summary>
public class CambiarEstadoUsuarioCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio;
    private readonly CambiarEstadoUsuarioCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public CambiarEstadoUsuarioCasoDeUsoPruebasUnitarias()
    {
        _mockUsuarioRepositorio = new Mock<IUsuarioRepositorio>();
        _casoDeUso = new CambiarEstadoUsuarioCasoDeUso(_mockUsuarioRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConUsuarioRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CambiarEstadoUsuarioCasoDeUso(null!));

        Assert.Equal("usuarioRepositorio", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConUsuarioNoEncontrado_DeberiaLanzarUsuarioNoEncontradoException()
    {
        var idUsuario = Guid.NewGuid();
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Usuario?)null);

        var ex = await Assert.ThrowsAsync<UsuarioNoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(idUsuario, true));

        Assert.Contains(idUsuario.ToString(), ex.Message);
        _mockUsuarioRepositorio.Verify(r => r.ActualizarAsync(It.IsAny<Entidades.Usuario>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoUsuarioYaEstaActivo_NoDeberiaLlamarActualizar()
    {
        var usuario = CrearUsuarioActivo();
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(usuario.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        await _casoDeUso.EjecutarAsync(usuario.IdUsuario, activo: true);

        _mockUsuarioRepositorio.Verify(r => r.ActualizarAsync(It.IsAny<Entidades.Usuario>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockUsuarioRepositorio.Verify(r => r.GuardarCambiosAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoUsuarioYaEstaInactivo_NoDeberiaLlamarActualizar()
    {
        var usuario = CrearUsuarioActivo();
        usuario.Desactivar("sistema");
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(usuario.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        await _casoDeUso.EjecutarAsync(usuario.IdUsuario, activo: false);

        _mockUsuarioRepositorio.Verify(r => r.ActualizarAsync(It.IsAny<Entidades.Usuario>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ActivandoUsuario_DeberiaLlamarActivarYActualizar()
    {
        var usuario = CrearUsuarioActivo();
        usuario.Desactivar("sistema");
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(usuario.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        await _casoDeUso.EjecutarAsync(usuario.IdUsuario, activo: true);

        _mockUsuarioRepositorio.Verify(r => r.ActualizarAsync(usuario, It.IsAny<CancellationToken>()), Times.Once);
        _mockUsuarioRepositorio.Verify(r => r.GuardarCambiosAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_DesactivandoUsuario_DeberiaLlamarDesactivarYActualizar()
    {
        var usuario = CrearUsuarioActivo();
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(usuario.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        await _casoDeUso.EjecutarAsync(usuario.IdUsuario, activo: false);

        _mockUsuarioRepositorio.Verify(r => r.ActualizarAsync(usuario, It.IsAny<CancellationToken>()), Times.Once);
        _mockUsuarioRepositorio.Verify(r => r.GuardarCambiosAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionDelRepositorio_DeberiaPropagarla()
    {
        var idUsuario = Guid.NewGuid();
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de BD"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(idUsuario, true));
    }

    private static Entidades.Usuario CrearUsuarioActivo()
    {
        var idCompania = Guid.NewGuid();
        return new Entidades.Usuario(
            "test@test.com",
            "Nombre",
            "Apellido",
            Entidades.TipoUsuario.Interno,
            idCompania);
    }
}
