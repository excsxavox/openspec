using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerUsuarioPorIdAffinityCasoDeUso"/>.
/// </summary>
public class ObtenerUsuarioPorIdAffinityCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IUsuarioRepositorio> _mockUsuarioRepositorio;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerUsuarioPorIdAffinityCasoDeUso _casoDeUso;

    public ObtenerUsuarioPorIdAffinityCasoDeUsoPruebasUnitarias()
    {
        _mockUsuarioRepositorio = new Mock<IUsuarioRepositorio>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerUsuarioPorIdAffinityCasoDeUso(
            _mockUsuarioRepositorio.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerUsuarioPorIdAffinityCasoDeUso(null!, _mockLogger.Object));

        Assert.Equal("usuarioRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerUsuarioPorIdAffinityCasoDeUso(_mockUsuarioRepositorio.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdAffinityInvalido_DeberiaRetornarNull()
    {
        var resultadoCero = await _casoDeUso.EjecutarAsync(0);
        var resultadoNegativo = await _casoDeUso.EjecutarAsync(-1);

        Assert.Null(resultadoCero);
        Assert.Null(resultadoNegativo);
        _mockUsuarioRepositorio.Verify(
            r => r.ObtenerPorIdAffinityAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioRetornaUsuario_DeberiaRetornarUsuario()
    {
        const int idAffinity = 4242;
        var usuario = CrearUsuarioConAffinity(idAffinity);
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAffinityAsync(idAffinity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        var resultado = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.Same(usuario, resultado);
        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioRetornaNull_DeberiaRetornarNull()
    {
        const int idAffinity = 99;
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAffinityAsync(idAffinity, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UsuarioEntidad?)null);

        var resultado = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<Exception>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRepositorioLanza_DeberiaLoguearYRetornarNull()
    {
        const int idAffinity = 77;
        var excepcion = new InvalidOperationException("fallo-bd");
        _mockUsuarioRepositorio
            .Setup(r => r.ObtenerPorIdAffinityAsync(idAffinity, It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcion);

        var resultado = await _casoDeUso.EjecutarAsync(idAffinity);

        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Error("Error al obtener usuario por IdAffinity", excepcion),
            Times.Once);
    }

    private static UsuarioEntidad CrearUsuarioConAffinity(int idAffinity)
    {
        var idCompania = Guid.NewGuid();
        var usuario = new UsuarioEntidad(
            "vendedor@test.com",
            "Ana",
            "Gomez",
            TipoUsuario.Interno,
            idCompania);
        usuario.EstablecerIdAffinity(idAffinity, "sistema");
        return usuario;
    }
}
