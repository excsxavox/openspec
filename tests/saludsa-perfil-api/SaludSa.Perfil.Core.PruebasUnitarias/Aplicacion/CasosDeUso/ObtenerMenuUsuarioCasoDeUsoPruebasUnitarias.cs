using System.Reflection;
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
/// Pruebas unitarias para <see cref="ObtenerMenuUsuarioCasoDeUso"/>.
/// </summary>
public class ObtenerMenuUsuarioCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IRepositorioUsuarioPerfil> _mockRepositorioUsuarioPerfil;
    private readonly Mock<IServicioMenuExterno> _mockServicioMenu;
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly ObtenerMenuUsuarioCasoDeUso _casoDeUso;

    /// <summary>
    /// Inicializa una nueva instancia de la clase de pruebas.
    /// </summary>
    public ObtenerMenuUsuarioCasoDeUsoPruebasUnitarias()
    {
        _mockRepositorioUsuarioPerfil = new Mock<IRepositorioUsuarioPerfil>();
        _mockServicioMenu = new Mock<IServicioMenuExterno>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();

        _casoDeUso = new ObtenerMenuUsuarioCasoDeUso(
            _mockRepositorioUsuarioPerfil.Object,
            _mockServicioMenu.Object,
            new ServicioConstruccionMenu(),
            _mockLoggerEventGrid.Object);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoNoExistePerfilActivo_DeberiaLanzarEntidadNoEncontradaException()
    {
        _mockRepositorioUsuarioPerfil
            .Setup(x => x.ObtenerPerfilActivoPorUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PerfilUsuario?)null);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            _casoDeUso.EjecutarAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_CuandoPerfilNoTieneComponentes_DeberiaRetornarMenuVacio()
    {
        var perfil = new PerfilEntidad("PERF", "Perfil", Guid.NewGuid(), null, "tester");
        var usuarioPerfil = CrearPerfilUsuario(perfil);

        _mockRepositorioUsuarioPerfil
            .Setup(x => x.ObtenerPerfilActivoPorUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioPerfil);

        var resultado = await _casoDeUso.EjecutarAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Empty(resultado.Menu);
        _mockServicioMenu.Verify(
            x => x.ObtenerComponentesPorIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoPerfilTieneComponentes_DeberiaRetornarMenuConstruido()
    {
        var idRaiz = Guid.NewGuid();
        var idHijo = Guid.NewGuid();
        var perfil = new PerfilEntidad("PERF", "Perfil", Guid.NewGuid(), null, "tester");
        perfil.AsignarComponentes(new List<(Guid, bool)> { (idRaiz, true), (idHijo, true) }, "tester");
        var usuarioPerfil = CrearPerfilUsuario(perfil);

        _mockRepositorioUsuarioPerfil
            .Setup(x => x.ObtenerPerfilActivoPorUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioPerfil);
        _mockServicioMenu
            .Setup(x => x.ObtenerComponentesPorIdsAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ComponenteMenuVO>
            {
                new(idRaiz, "RAIZ", "Raiz", null, "/raiz", 1, true, true, null),
                new(idHijo, "HIJO", "Hijo", null, "/hijo", 2, true, true, idRaiz)
            });

        var resultado = await _casoDeUso.EjecutarAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Single(resultado.Menu);
        Assert.Single(resultado.Menu[0].Children);
    }

    private static PerfilUsuario CrearPerfilUsuario(PerfilEntidad perfil)
    {
        var perfilUsuario = new PerfilUsuario(
            Guid.NewGuid(),
            perfil.IdPerfil,
            perfil.IdCompania,
            DateTime.UtcNow,
            null,
            "tester");

        var propiedadPerfil = typeof(PerfilUsuario).GetProperty(
            "Perfil",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        propiedadPerfil!.SetValue(perfilUsuario, perfil);

        return perfilUsuario;
    }
}
