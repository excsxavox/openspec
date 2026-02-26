using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using Entidades = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using PerfilDto = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios.PerfilDto;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ListarUsuariosCasoDeUso"/>.
/// </summary>
public class ListarUsuariosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio;
    private readonly Mock<IServicioPerfilUsuario> _mockServicioPerfilUsuario;
    private readonly ListarUsuariosCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ListarUsuariosCasoDeUsoPruebasUnitarias()
    {
        _mockUsuarioRepositorio = new Mock<IUsuarioRepositorio>();
        _mockServicioPerfilUsuario = new Mock<IServicioPerfilUsuario>();
        _casoDeUso = new ListarUsuariosCasoDeUso(
            _mockUsuarioRepositorio.Object,
            _mockServicioPerfilUsuario.Object);
    }

    [Fact]
    public async Task EjecutarAsync_SinUsuarios_DeberiaRetornarRespuestaVacia()
    {
        var idCompania = Guid.NewGuid();
        var solicitud = new ListarUsuariosSolicitud(
            IdCompania: idCompania,
            Page: 1,
            PageSize: 10,
            IdPerfiles: null,
            Estado: null,
            Identificacion: null,
            Correo: null,
            Busqueda: null);
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerConPaginacionAsync(It.IsAny<ObtenerUsuariosOpciones>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Usuario>(), 0));

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Usuarios);
        Assert.Equal(0, resultado.TotalRegistros);
        Assert.Equal(1, resultado.NumeroPagina);
        Assert.Equal(10, resultado.TamanoPagina);
        Assert.Equal(0, resultado.TotalPaginas);
    }

    [Fact]
    public async Task EjecutarAsync_ConUsuarios_DeberiaRetornarRespuestaPaginada()
    {
        var idCompania = Guid.NewGuid();
        var usuario = new Entidades.Usuario("u@b.com", "Nombre", "Apellido", Entidades.TipoUsuario.Interno, idCompania);
        var solicitud = new ListarUsuariosSolicitud(
            IdCompania: idCompania,
            Page: 1,
            PageSize: 10,
            IdPerfiles: null,
            Estado: null,
            Identificacion: null,
            Correo: null,
            Busqueda: null);
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerConPaginacionAsync(It.IsAny<ObtenerUsuariosOpciones>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new List<Entidades.Usuario> { usuario }, 1));
        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerPerfilesActivosPorUsuariosAsync(It.IsAny<List<Guid>>(), idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PerfilDto?>());

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Usuarios);
        Assert.Equal(1, resultado.TotalRegistros);
        Assert.Equal(1, resultado.NumeroPagina);
        Assert.Equal(10, resultado.TamanoPagina);
        Assert.Equal(1, resultado.TotalPaginas);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdPerfilesSinUsuarios_DeberiaRetornarListaVaciaSinLlamarRepositorio()
    {
        var idCompania = Guid.NewGuid();
        var solicitud = new ListarUsuariosSolicitud(
            IdCompania: idCompania,
            Page: 1,
            PageSize: 10,
            IdPerfiles: new List<Guid> { Guid.NewGuid() },
            Estado: null,
            Identificacion: null,
            Correo: null,
            Busqueda: null);
        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerUsuariosPorPerfilesAsync(It.IsAny<List<Guid>>(), idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>());

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Usuarios);
        Assert.Equal(0, resultado.TotalRegistros);
        _mockUsuarioRepositorio.Verify(
            r => r.ObtenerConPaginacionAsync(It.IsAny<ObtenerUsuariosOpciones>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
