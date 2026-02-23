using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using Entidades = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerUsuarioCasoDeUso"/>.
/// </summary>
public class ObtenerUsuarioCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio;
    private readonly Mock<IUsuarioZonaRepositorio> _mockUsuarioZonaRepositorio;
    private readonly Mock<IUsuarioLugarRepositorio> _mockUsuarioLugarRepositorio;
    private readonly Mock<ILugarRepositorio> _mockLugarRepositorio;
    private readonly Mock<IServicioPerfilUsuario> _mockServicioPerfilUsuario;
    private readonly JerarquiaHelper _jerarquiaHelper;
    private readonly ObtenerUsuarioCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerUsuarioCasoDeUsoPruebasUnitarias()
    {
        _mockUsuarioRepositorio = new Mock<IUsuarioRepositorio>();
        _mockUsuarioZonaRepositorio = new Mock<IUsuarioZonaRepositorio>();
        _mockUsuarioLugarRepositorio = new Mock<IUsuarioLugarRepositorio>();
        _mockLugarRepositorio = new Mock<ILugarRepositorio>();
        _mockServicioPerfilUsuario = new Mock<IServicioPerfilUsuario>();
        var mockJerarquiaZona = new Mock<IJerarquiaZonaRepositorio>();
        _jerarquiaHelper = new JerarquiaHelper(mockJerarquiaZona.Object, _mockLugarRepositorio.Object);
        _casoDeUso = new ObtenerUsuarioCasoDeUso(
            _mockUsuarioRepositorio.Object,
            _mockUsuarioZonaRepositorio.Object,
            _mockUsuarioLugarRepositorio.Object,
            _mockLugarRepositorio.Object,
            _mockServicioPerfilUsuario.Object,
            _jerarquiaHelper);
    }

    [Fact]
    public async Task EjecutarAsync_ConUsuarioNoEncontrado_DeberiaLanzarUsuarioNoEncontradoException()
    {
        var idUsuario = Guid.NewGuid();
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Usuario?)null);

        var ex = await Assert.ThrowsAsync<UsuarioNoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(idUsuario));

        Assert.Contains(idUsuario.ToString(), ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarUsuarioRespuesta()
    {
        var usuario = new Entidades.Usuario("u@b.com", "Nombre", "Apellido", Entidades.TipoUsuario.Interno, Guid.NewGuid());
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(usuario.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        _mockUsuarioZonaRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(usuario.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.UsuarioZona?)null);
        _mockUsuarioLugarRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(usuario.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Entidades.UsuarioLugar>());
        _mockServicioPerfilUsuario
            .Setup(s => s.ObtenerIdPerfilAsync(usuario.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)null);

        var resultado = await _casoDeUso.EjecutarAsync(usuario.IdUsuario);

        Assert.NotNull(resultado);
        Assert.Equal(usuario.IdUsuario, resultado.IdUsuario);
        Assert.Equal(usuario.Correo, resultado.Correo);
        Assert.Equal(usuario.Nombre, resultado.Nombre);
        Assert.Equal(usuario.Apellido, resultado.Apellido);
        Assert.Null(resultado.ZonaJerarquia);
        Assert.NotNull(resultado.Lugares);
        Assert.Empty(resultado.Lugares);
        Assert.Null(resultado.IdPerfil);
    }
}
