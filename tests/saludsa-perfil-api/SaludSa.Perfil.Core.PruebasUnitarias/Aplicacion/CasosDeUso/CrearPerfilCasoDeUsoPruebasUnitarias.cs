using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Dominio.ValueObjects;
using SaludSa.Perfil.Core.Puertos;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="CrearPerfilCasoDeUso"/>.
/// </summary>
public class CrearPerfilCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IRepositorioPerfil> _mockRepositorio;
    private readonly Mock<IServicioMenuExterno> _mockServicioMenu;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly CrearPerfilCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de la clase de pruebas.
    /// </summary>
    public CrearPerfilCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IRepositorioPerfil>();
        _mockServicioMenu = new Mock<IServicioMenuExterno>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _casoDeUso = new CrearPerfilCasoDeUso(
            _mockRepositorio.Object,
            _mockServicioMenu.Object,
            _mockLoggerEventGrid.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var excepcion = Assert.Throws<ArgumentNullException>(() =>
            new CrearPerfilCasoDeUso(null!, _mockServicioMenu.Object, _mockLoggerEventGrid.Object));
        Assert.Equal("repositorio", excepcion.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioMenuNull_DeberiaLanzarArgumentNullException()
    {
        var excepcion = Assert.Throws<ArgumentNullException>(() =>
            new CrearPerfilCasoDeUso(_mockRepositorio.Object, null!, _mockLoggerEventGrid.Object));
        Assert.Equal("servicioMenu", excepcion.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var excepcion = Assert.Throws<ArgumentNullException>(() =>
            new CrearPerfilCasoDeUso(_mockRepositorio.Object, _mockServicioMenu.Object, null!));
        Assert.Equal("loggerEventGrid", excepcion.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoNoExisteIdCompania_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitud(idCompania: null);

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, null, "tester", CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_CuandoExisteCodigo_DeberiaLanzarEntidadYaExisteException()
    {
        _mockRepositorio.Setup(x => x.ExisteCodigoAsync("COD", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<EntidadYaExisteException>(() =>
            _casoDeUso.EjecutarAsync(CrearSolicitud(), Guid.NewGuid(), "tester", CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_CuandoComponenteNoExiste_DeberiaLanzarValidacionDominioException()
    {
        _mockRepositorio.Setup(x => x.ExisteCodigoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockRepositorio.Setup(x => x.ExisteNombreAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockServicioMenu.Setup(x => x.ObtenerComponentesPorIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ComponenteMenuVO>());

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(CrearSolicitud(), Guid.NewGuid(), "tester", CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_CuandoComponenteNoEsVisible_DeberiaLanzarValidacionDominioException()
    {
        var idComponente = Guid.NewGuid();
        var solicitud = CrearSolicitud(componentes: new List<ComponenteUICrearDto> { new(idComponente, true) });

        _mockRepositorio.Setup(x => x.ExisteCodigoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockRepositorio.Setup(x => x.ExisteNombreAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockServicioMenu.Setup(x => x.ObtenerComponentesPorIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ComponenteMenuVO>
            {
                new(idComponente, "CMP", "Componente", null, null, 1, false, true, null)
            });

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, Guid.NewGuid(), "tester", CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_Exitoso_DeberiaRetornarPerfilCreado()
    {
        var idComponente = Guid.NewGuid();
        var solicitud = CrearSolicitud(componentes: new List<ComponenteUICrearDto> { new(idComponente, true) });
        var compania = Guid.NewGuid();

        _mockRepositorio.Setup(x => x.ExisteCodigoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockRepositorio.Setup(x => x.ExisteNombreAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockServicioMenu.Setup(x => x.ObtenerComponentesPorIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ComponenteMenuVO>
            {
                new(idComponente, "CMP", "Componente", null, null, 1, true, true, null)
            });
        _mockRepositorio.Setup(x => x.CrearAsync(It.IsAny<PerfilEntidad>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PerfilEntidad p, CancellationToken _) => p);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud, compania, "tester", CancellationToken.None);

        Assert.Equal("COD", resultado.CodigoPerfil);
        Assert.Equal(1, resultado.TotalComponentesAsignados);
        _mockRepositorio.Verify(x => x.CrearAsync(It.IsAny<PerfilEntidad>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static CrearPerfilSolicitud CrearSolicitud(
        Guid? idCompania = null,
        List<ComponenteUICrearDto>? componentes = null)
    {
        return new CrearPerfilSolicitud(
            "COD",
            "Perfil nuevo",
            "Descripcion",
            idCompania,
            true,
            componentes ?? new List<ComponenteUICrearDto> { new(Guid.NewGuid(), true) });
    }
}
