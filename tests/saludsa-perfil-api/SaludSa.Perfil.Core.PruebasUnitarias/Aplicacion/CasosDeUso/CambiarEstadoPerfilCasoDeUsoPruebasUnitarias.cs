using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="CambiarEstadoPerfilCasoDeUso"/>.
/// </summary>
public class CambiarEstadoPerfilCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IRepositorioPerfil> _mockRepositorio;
    private readonly CambiarEstadoPerfilCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de la clase de pruebas.
    /// </summary>
    public CambiarEstadoPerfilCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IRepositorioPerfil>();
        _casoDeUso = new CambiarEstadoPerfilCasoDeUso(_mockRepositorio.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var excepcion = Assert.Throws<ArgumentNullException>(() =>
            new CambiarEstadoPerfilCasoDeUso(null!));
        Assert.Equal("repositorio", excepcion.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoPerfilNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        _mockRepositorio
            .Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SaludSa.Perfil.Core.Dominio.Entidades.Perfil?)null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _casoDeUso.EjecutarAsync(Guid.NewGuid(), true, "tester", CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_CuandoEstadoCambia_DeberiaGuardarYRetornarEstadoActualizado()
    {
        var perfil = CrearPerfil(activoInicial: false);

        _mockRepositorio
            .Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfil);
        _mockRepositorio
            .Setup(x => x.GuardarPerfilAsync(perfil, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var resultado = await _casoDeUso.EjecutarAsync(
            perfil.IdPerfil,
            true,
            "tester",
            CancellationToken.None);

        Assert.True(resultado.Activo);
        _mockRepositorio.Verify(x => x.GuardarPerfilAsync(perfil, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoEstadoNoCambia_DeberiaGuardarSinModificarEstado()
    {
        var perfil = CrearPerfil(activoInicial: true);

        _mockRepositorio
            .Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfil);
        _mockRepositorio
            .Setup(x => x.GuardarPerfilAsync(perfil, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var resultado = await _casoDeUso.EjecutarAsync(
            perfil.IdPerfil,
            true,
            "tester",
            CancellationToken.None);

        Assert.True(resultado.Activo);
        _mockRepositorio.Verify(x => x.GuardarPerfilAsync(perfil, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static SaludSa.Perfil.Core.Dominio.Entidades.Perfil CrearPerfil(bool activoInicial)
    {
        var perfil = new SaludSa.Perfil.Core.Dominio.Entidades.Perfil(
            "PERFIL",
            "Perfil base",
            Guid.NewGuid(),
            "desc",
            "tester");

        if (!activoInicial)
        {
            perfil.Eliminar("tester");
        }

        return perfil;
    }
}
