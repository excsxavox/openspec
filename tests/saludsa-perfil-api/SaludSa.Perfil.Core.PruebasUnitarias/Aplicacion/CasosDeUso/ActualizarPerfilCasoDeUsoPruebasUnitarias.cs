using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Dominio.ValueObjects;
using SaludSa.Perfil.Core.Puertos;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ActualizarPerfilCasoDeUso"/>.
/// </summary>
public class ActualizarPerfilCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IRepositorioPerfil> _mockRepositorio;
    private readonly Mock<IServicioMenuExterno> _mockServicioMenu;
    private readonly ActualizarPerfilCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de la clase de pruebas.
    /// </summary>
    public ActualizarPerfilCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IRepositorioPerfil>();
        _mockServicioMenu = new Mock<IServicioMenuExterno>();
        _casoDeUso = new ActualizarPerfilCasoDeUso(
            _mockRepositorio.Object,
            _mockServicioMenu.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var excepcion = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarPerfilCasoDeUso(null!, _mockServicioMenu.Object));
        Assert.Equal("repositorio", excepcion.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioMenuNull_DeberiaLanzarArgumentNullException()
    {
        var excepcion = Assert.Throws<ArgumentNullException>(() =>
            new ActualizarPerfilCasoDeUso(_mockRepositorio.Object, null!));
        Assert.Equal("servicioMenu", excepcion.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoPerfilNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        _mockRepositorio
            .Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PerfilEntidad?)null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _casoDeUso.EjecutarAsync(CrearSolicitud(), Guid.NewGuid(), "tester", CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_CuandoNombreDuplicado_DeberiaLanzarEntidadYaExisteException()
    {
        var perfil = CrearPerfil();
        _mockRepositorio.Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(perfil);
        _mockRepositorio.Setup(x => x.ExisteNombreParaOtroPerfilAsync(
            It.IsAny<string>(),
            perfil.IdCompania,
            It.IsAny<Guid>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<EntidadYaExisteException>(() =>
            _casoDeUso.EjecutarAsync(CrearSolicitud(perfil.IdPerfil), Guid.NewGuid(), "tester", CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_CuandoComponenteNoExiste_DeberiaLanzarValidacionDominioException()
    {
        var perfil = CrearPerfil();
        var solicitud = CrearSolicitud(perfil.IdPerfil, new List<ComponenteUICrearDto> { new(Guid.NewGuid(), true) });

        _mockRepositorio.Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(perfil);
        _mockRepositorio.Setup(x => x.ExisteNombreParaOtroPerfilAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockServicioMenu.Setup(x => x.ObtenerComponentesPorIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ComponenteMenuVO>());

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, Guid.NewGuid(), "tester", CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_CuandoComponenteMarcadoVisiblePeroNoVisibleEnMenu_DeberiaLanzarValidacionDominioException()
    {
        var perfil = CrearPerfil();
        var idComponente = Guid.NewGuid();
        var solicitud = CrearSolicitud(perfil.IdPerfil, new List<ComponenteUICrearDto> { new(idComponente, true) });

        _mockRepositorio.Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(perfil);
        _mockRepositorio.Setup(x => x.ExisteNombreParaOtroPerfilAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockServicioMenu.Setup(x => x.ObtenerComponentesPorIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ComponenteMenuVO>
            {
                new(idComponente, "CMP", "Componente", null, null, 1, false, true, null)
            });

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, Guid.NewGuid(), "tester", CancellationToken.None));

        Assert.Contains("no está visible", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_SinComponentes_DeberiaActualizarPerfilYRetornarDto()
    {
        var perfil = CrearPerfil();
        var solicitud = CrearSolicitud(perfil.IdPerfil, new List<ComponenteUICrearDto>());

        _mockRepositorio.Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(perfil);
        _mockRepositorio.Setup(x => x.ExisteNombreParaOtroPerfilAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockRepositorio.Setup(x => x.ActualizarPerfilCompletoAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<bool>(),
                It.Is<List<(Guid idComponenteUI, bool esVisible)>>(l => l.Count == 0),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((perfil, 0, 0, 0));

        var resultado = await _casoDeUso.EjecutarAsync(solicitud, Guid.NewGuid(), "tester", CancellationToken.None);

        Assert.Equal(perfil.IdPerfil, resultado.IdPerfil);
        Assert.Equal(0, resultado.TotalComponentesAsignados);
        Assert.Equal(0, resultado.ComponentesCreados);
        Assert.Equal(0, resultado.ComponentesActualizados);
        _mockServicioMenu.Verify(x => x.ObtenerComponentesPorIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarPerfilActualizado()
    {
        var perfil = CrearPerfil();
        var idComponente = Guid.NewGuid();
        var solicitud = CrearSolicitud(perfil.IdPerfil, new List<ComponenteUICrearDto> { new(idComponente, true) });

        _mockRepositorio.Setup(x => x.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(perfil);
        _mockRepositorio.Setup(x => x.ExisteNombreParaOtroPerfilAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockServicioMenu.Setup(x => x.ObtenerComponentesPorIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ComponenteMenuVO>
            {
                new(idComponente, "CMP", "Componente", null, null, 1, true, true, null)
            });
        _mockRepositorio.Setup(x => x.ActualizarPerfilCompletoAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<bool>(),
                It.IsAny<List<(Guid idComponenteUI, bool esVisible)>>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((perfil, 1, 1, 0));

        var resultado = await _casoDeUso.EjecutarAsync(solicitud, Guid.NewGuid(), "tester", CancellationToken.None);

        Assert.Equal(perfil.IdPerfil, resultado.IdPerfil);
        Assert.Equal(1, resultado.TotalComponentesAsignados);
    }

    private static PerfilEntidad CrearPerfil()
    {
        return new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), "desc", "tester");
    }

    private static ActualizarPerfilSolicitud CrearSolicitud(Guid? idPerfil = null, List<ComponenteUICrearDto>? componentes = null)
    {
        return new ActualizarPerfilSolicitud(
            idPerfil ?? Guid.NewGuid(),
            "Perfil actualizado",
            "Nueva descripcion",
            true,
            componentes ?? new List<ComponenteUICrearDto>());
    }
}
