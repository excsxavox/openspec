using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core.Aplicacion.CasosDeUso;
using SaludSa.Perfil.Core.Aplicacion.Servicios;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Core.Dominio.ValueObjects;
using SaludSa.Perfil.Core.Puertos;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerPerfilPorIdCasoDeUso"/>.
/// </summary>
public class ObtenerPerfilPorIdCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IRepositorioPerfil> _mockRepositorio;
    private readonly Mock<IServicioMenuExterno> _mockServicioMenu;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly ObtenerPerfilPorIdCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de la clase de pruebas.
    /// </summary>
    public ObtenerPerfilPorIdCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorio = new Mock<IRepositorioPerfil>();
        _mockServicioMenu = new Mock<IServicioMenuExterno>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();

        _casoDeUso = new ObtenerPerfilPorIdCasoDeUso(
            _mockRepositorio.Object,
            _mockServicioMenu.Object,
            new ServicioMapeoPerfilComponente(),
            _mockLoggerEventGrid.Object);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoPerfilNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        _mockRepositorio
            .Setup(x => x.ObtenerPorIdConComponentesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PerfilEntidad?)null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _casoDeUso.EjecutarAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_CuandoPerfilNoTieneComponentesActivos_DeberiaRetornarListaVacia()
    {
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), "desc", "tester");
        perfil.AsignarComponentes(new List<(Guid, bool)> { (Guid.NewGuid(), true) }, "tester");
        foreach (var componente in perfil.PerfilComponentesUI)
        {
            componente.Eliminar("tester");
        }

        _mockRepositorio
            .Setup(x => x.ObtenerPorIdConComponentesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfil);

        var resultado = await _casoDeUso.EjecutarAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Empty(resultado.ComponentesUI);
        _mockServicioMenu.Verify(
            x => x.ObtenerComponentesPorIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConComponentesActivos_DeberiaMapearComponentes()
    {
        var idComponente = Guid.NewGuid();
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), "desc", "tester");
        perfil.AsignarComponentes(new List<(Guid, bool)> { (idComponente, true) }, "tester");

        _mockRepositorio
            .Setup(x => x.ObtenerPorIdConComponentesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfil);
        _mockServicioMenu
            .Setup(x => x.ObtenerComponentesPorIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ComponenteMenuVO>
            {
                new(idComponente, "CMP", "Componente", "ico", "/ruta", 1, true, true, null)
            });

        var resultado = await _casoDeUso.EjecutarAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Single(resultado.ComponentesUI);
        Assert.Equal("CMP", resultado.ComponentesUI[0].CodigoComponente);
    }
}
