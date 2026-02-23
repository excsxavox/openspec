using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using Entidades = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerUsuariosPorJerarquiaCasoDeUso"/>.
/// </summary>
public class ObtenerUsuariosPorJerarquiaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio;
    private readonly Mock<IUsuarioZonaRepositorio> _mockUsuarioZonaRepositorio;
    private readonly Mock<IJerarquiaZonaRepositorio> _mockJerarquiaZonaRepositorio;
    private readonly Mock<ILugarRepositorio> _mockLugarRepositorio;
    private readonly ObtenerUsuariosPorJerarquiaCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de las pruebas unitarias.
    /// </summary>
    public ObtenerUsuariosPorJerarquiaCasoDeUsoPruebasUnitarias()
    {
        _mockUsuarioRepositorio = new Mock<IUsuarioRepositorio>();
        _mockUsuarioZonaRepositorio = new Mock<IUsuarioZonaRepositorio>();
        _mockJerarquiaZonaRepositorio = new Mock<IJerarquiaZonaRepositorio>();
        _mockLugarRepositorio = new Mock<ILugarRepositorio>();
        _casoDeUso = new ObtenerUsuariosPorJerarquiaCasoDeUso(
            _mockUsuarioRepositorio.Object,
            _mockUsuarioZonaRepositorio.Object,
            _mockJerarquiaZonaRepositorio.Object,
            _mockLugarRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConUsuarioRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerUsuariosPorJerarquiaCasoDeUso(
                null!,
                _mockUsuarioZonaRepositorio.Object,
                _mockJerarquiaZonaRepositorio.Object,
                _mockLugarRepositorio.Object));

        Assert.Equal("usuarioRepositorio", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConUsuarioAutenticadoNoEncontrado_DeberiaLanzarInvalidOperationException()
    {
        var idUsuario = Guid.NewGuid();
        var solicitud = new ObtenerUsuariosPorJerarquiaSolicitud(null, null);
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.Usuario?)null);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(idUsuario, solicitud));

        Assert.Contains(idUsuario.ToString(), ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_SinIdAffinity_DeberiaRetornarSoloUsuarioAutenticado()
    {
        var usuario = new Entidades.Usuario("u@b.com", "Nombre", "Apellido", Entidades.TipoUsuario.Interno, Guid.NewGuid());
        var solicitud = new ObtenerUsuariosPorJerarquiaSolicitud(null, null);
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAsync(usuario.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        _mockUsuarioZonaRepositorio
            .Setup(r => r.ObtenerPorUsuarioAsync(usuario.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Entidades.UsuarioZona?)null);

        var resultado = await _casoDeUso.EjecutarAsync(usuario.IdUsuario, solicitud);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(usuario.IdUsuario, resultado[0].IdUsuario);
        Assert.Equal(usuario.Nombre, resultado[0].Nombres);
        Assert.Equal(usuario.Apellido, resultado[0].Apellidos);
    }
}
