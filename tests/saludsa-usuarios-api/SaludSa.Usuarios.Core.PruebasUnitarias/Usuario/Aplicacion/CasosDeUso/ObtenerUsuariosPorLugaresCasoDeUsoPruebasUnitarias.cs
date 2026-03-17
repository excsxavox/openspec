using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using Entidades = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerUsuariosPorLugaresCasoDeUso"/>.
/// </summary>
public class ObtenerUsuariosPorLugaresCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio;
    private readonly Mock<IServicioPerfilUsuario> _mockServicioPerfilUsuario;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerUsuariosPorLugaresCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerUsuariosPorLugaresCasoDeUsoPruebasUnitarias()
    {
        _mockUsuarioRepositorio = new Mock<IUsuarioRepositorio>();
        _mockServicioPerfilUsuario = new Mock<IServicioPerfilUsuario>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerUsuariosPorLugaresCasoDeUso(
            _mockUsuarioRepositorio.Object,
            _mockServicioPerfilUsuario.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task EjecutarAsync_ConUsuarioAutenticadoNoEncontrado_DeberiaLanzarInvalidOperationException()
    {
        var idUsuario = Guid.NewGuid();
        var solicitud = new ObtenerUsuariosPorLugaresSolicitud(null, new List<Guid> { Guid.NewGuid() });
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Usuario?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(idUsuario, solicitud));

        Assert.Contains(idUsuario.ToString(), ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdLugaresVacio_DeberiaRetornarListaVacia()
    {
        var idUsuario = Guid.NewGuid();
        var usuario = new Entidades.Usuario("a@b.com", "N", "A", Entidades.TipoUsuario.Interno, Guid.NewGuid());
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        var solicitud = new ObtenerUsuariosPorLugaresSolicitud(null, new List<Guid>());

        var resultado = await _casoDeUso.EjecutarAsync(idUsuario, solicitud);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockUsuarioRepositorio.Verify(r => r.ObtenerPorLugaresAsync(It.IsAny<Guid>(), It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarListaUsuarios()
    {
        var idUsuario = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var usuarioAutenticado = new Entidades.Usuario("auth@b.com", "Auth", "User", Entidades.TipoUsuario.Interno, idCompania);
        var usuarioEnLugar = new Entidades.Usuario("otro@b.com", "Otro", "User", Entidades.TipoUsuario.Interno, idCompania);
        var idLugares = new List<Guid> { Guid.NewGuid() };
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioAutenticado);
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorLugaresAsync(idCompania, idLugares, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Entidades.Usuario> { usuarioEnLugar });
        var solicitud = new ObtenerUsuariosPorLugaresSolicitud(null, idLugares);

        var resultado = await _casoDeUso.EjecutarAsync(idUsuario, solicitud);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(usuarioEnLugar.IdUsuario, resultado[0].IdUsuario);
        Assert.Equal(usuarioEnLugar.Nombre, resultado[0].Nombres);
        Assert.Equal(usuarioEnLugar.Apellido, resultado[0].Apellidos);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaLoguearYLanzarInvalidOperationException()
    {
        var idUsuario = Guid.NewGuid();
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error BD"));
        var solicitud = new ObtenerUsuariosPorLugaresSolicitud(null, new List<Guid> { Guid.NewGuid() });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(idUsuario, solicitud));
    }
}
