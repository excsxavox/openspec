using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using Entidades = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using PerfilDto = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.PerfilDto;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ExportarUsuariosCasoDeUso"/>.
/// </summary>
public class ExportarUsuariosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio;
    private readonly Mock<IServicioPerfilUsuario> _mockServicioPerfilUsuario;
    private readonly ExportarUsuariosCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ExportarUsuariosCasoDeUsoPruebasUnitarias()
    {
        _mockUsuarioRepositorio = new Mock<IUsuarioRepositorio>();
        _mockServicioPerfilUsuario = new Mock<IServicioPerfilUsuario>();
        _casoDeUso = new ExportarUsuariosCasoDeUso(
            _mockUsuarioRepositorio.Object,
            _mockServicioPerfilUsuario.Object);
    }

    [Fact]
    public void Constructor_ConUsuarioRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportarUsuariosCasoDeUso(null!, _mockServicioPerfilUsuario.Object));

        Assert.Equal("usuarioRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioPerfilNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ExportarUsuariosCasoDeUso(_mockUsuarioRepositorio.Object, null!));

        Assert.Equal("servicioPerfilUsuario", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_SinUsuarios_DeberiaRetornarListaVacia()
    {
        var idCompania = Guid.NewGuid();
        var solicitud = new ExportarUsuariosSolicitud(
            IdCompania: idCompania,
            IdPerfiles: null,
            Estado: null,
            Identificacion: null,
            Correo: null,
            Busqueda: null);
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerTodosConFiltrosAsync(idCompania, null, null, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Entidades.Usuario>());

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task EjecutarAsync_ConUsuarios_DeberiaRetornarListaMapeada()
    {
        var idCompania = Guid.NewGuid();
        var usuario = new Entidades.Usuario("u@b.com", "Nombre", "Apellido", Entidades.TipoUsuario.Interno, idCompania);
        var solicitud = new ExportarUsuariosSolicitud(
            IdCompania: idCompania,
            IdPerfiles: null,
            Estado: null,
            Identificacion: null,
            Correo: null,
            Busqueda: null);
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerTodosConFiltrosAsync(idCompania, null, null, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Entidades.Usuario> { usuario });
        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerPerfilesActivosPorUsuariosAsync(It.IsAny<List<Guid>>(), idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PerfilDto?>());

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(usuario.IdUsuario, resultado[0].IdUsuario);
        Assert.Equal(usuario.Nombre, resultado[0].Nombres);
        Assert.Equal(usuario.Apellido, resultado[0].Apellidos);
    }
}
