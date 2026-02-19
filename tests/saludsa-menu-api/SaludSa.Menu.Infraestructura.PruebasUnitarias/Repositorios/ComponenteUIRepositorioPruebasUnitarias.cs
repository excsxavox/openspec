using Microsoft.EntityFrameworkCore;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Infraestructura.Persistencia;
using SaludSa.Menu.Infraestructura.Repositorios;

namespace SaludSa.Menu.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="ComponenteUIRepositorio"/>.
/// </summary>
public class ComponenteUIRepositorioPruebasUnitarias
{
    private MenuContextoDb CrearContexto()
    {
        var options = new DbContextOptionsBuilder<MenuContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new MenuContextoDb(options);
    }

    [Fact]
    public async Task ObtenerPorIdsAsync_ConIdsExistentes_DeberiaRetornarComponentes()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUIRepositorio(contexto);

        var componente1 = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP1",
            NombreComponente: "Componente 1",
            Ruta: "/ruta1",
            Icono: "icon1",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        var componente2 = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP2",
            NombreComponente: "Componente 2",
            Ruta: "/ruta2",
            Icono: "icon2",
            Orden: 2,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        contexto.ComponentesUI.AddRange(componente1, componente2);
        await contexto.SaveChangesAsync();

        var ids = new[] { componente1.IdComponenteUI, componente2.IdComponenteUI };

        // Act
        var resultado = await repositorio.ObtenerPorIdsAsync(ids, CancellationToken.None);

        // Assert
        var lista = resultado.ToList();
        Assert.Equal(2, lista.Count);
        Assert.Contains(lista, c => c.IdComponenteUI == componente1.IdComponenteUI);
        Assert.Contains(lista, c => c.IdComponenteUI == componente2.IdComponenteUI);
        Assert.Equal(1, lista[0].Orden); // Verificar orden
    }

    [Fact]
    public async Task ObtenerPorIdsAsync_ConIdsNoExistentes_DeberiaRetornarListaVacia()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUIRepositorio(contexto);

        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };

        // Act
        var resultado = await repositorio.ObtenerPorIdsAsync(ids, CancellationToken.None);

        // Assert
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerTodosActivosYVisiblesAsync_DeberiaRetornarSoloActivosYVisibles()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUIRepositorio(contexto);

        var componenteActivoVisible = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP1",
            NombreComponente: "Componente Activo Visible",
            Ruta: "/ruta1",
            Icono: "icon1",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        var componenteInactivo = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP2",
            NombreComponente: "Componente Inactivo",
            Ruta: "/ruta2",
            Icono: "icon2",
            Orden: 2,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));
        componenteInactivo.Eliminar("test");

        var componenteNoVisible = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP3",
            NombreComponente: "Componente No Visible",
            Ruta: "/ruta3",
            Icono: "icon3",
            Orden: 3,
            EsVisible: false,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        contexto.ComponentesUI.AddRange(componenteActivoVisible, componenteInactivo, componenteNoVisible);
        await contexto.SaveChangesAsync();

        // Act
        var resultado = await repositorio.ObtenerTodosActivosYVisiblesAsync(CancellationToken.None);

        // Assert
        var lista = resultado.ToList();
        Assert.Single(lista);
        Assert.Equal(componenteActivoVisible.IdComponenteUI, lista[0].IdComponenteUI);
    }

    [Fact]
    public async Task ObtenerPorCodigoAsync_ConCodigoExistente_DeberiaRetornarComponente()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUIRepositorio(contexto);

        var componente = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP1",
            NombreComponente: "Componente 1",
            Ruta: "/ruta1",
            Icono: "icon1",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        contexto.ComponentesUI.Add(componente);
        await contexto.SaveChangesAsync();

        // Act
        var resultado = await repositorio.ObtenerPorCodigoAsync("COMP1", CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(componente.IdComponenteUI, resultado.IdComponenteUI);
        Assert.Equal("COMP1", resultado.CodigoComponente);
    }

    [Fact]
    public async Task ObtenerPorCodigoAsync_ConCodigoNoExistente_DeberiaRetornarNull()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUIRepositorio(contexto);

        // Act
        var resultado = await repositorio.ObtenerPorCodigoAsync("NOEXISTE", CancellationToken.None);

        // Assert
        Assert.Null(resultado);
    }
}
