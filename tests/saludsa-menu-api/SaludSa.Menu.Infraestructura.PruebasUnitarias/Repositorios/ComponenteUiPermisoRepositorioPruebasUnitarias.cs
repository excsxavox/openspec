using Microsoft.EntityFrameworkCore;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Infraestructura.Persistencia;
using SaludSa.Menu.Infraestructura.Repositorios;

namespace SaludSa.Menu.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="ComponenteUiPermisoRepositorio"/>.
/// </summary>
public class ComponenteUiPermisoRepositorioPruebasUnitarias
{
    private MenuContextoDb CrearContexto()
    {
        var options = new DbContextOptionsBuilder<MenuContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new MenuContextoDb(options);
    }

    [Fact]
    public async Task ObtenerPorComponenteUIAsync_DeberiaRetornarRelacionesDelComponente()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUiPermisoRepositorio(contexto);

        var componente = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP1",
            NombreComponente: "Componente 1",
            Ruta: "/ruta1",
            Icono: "icon1",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        var permiso = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        contexto.ComponentesUI.Add(componente);
        contexto.Permisos.Add(permiso);
        await contexto.SaveChangesAsync();

        var relacion = new ComponenteUiPermiso(
            idComponenteUI: componente.IdComponenteUI,
            idPermiso: permiso.IdPermiso,
            permitido: true,
            usuarioAuditoria: "test");

        contexto.ComponenteUiPermisos.Add(relacion);
        await contexto.SaveChangesAsync();

        // Act
        var resultado = await repositorio.ObtenerPorComponenteUIAsync(componente.IdComponenteUI, CancellationToken.None);

        // Assert
        var lista = resultado.ToList();
        Assert.Single(lista);
        Assert.Equal(componente.IdComponenteUI, lista[0].IdComponenteUI);
        Assert.Equal(permiso.IdPermiso, lista[0].IdPermiso);
        Assert.True(lista[0].Permitido);
    }

    [Fact]
    public async Task ObtenerPorPermisoAsync_DeberiaRetornarRelacionesDelPermiso()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUiPermisoRepositorio(contexto);

        var componente = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP1",
            NombreComponente: "Componente 1",
            Ruta: "/ruta1",
            Icono: "icon1",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        var permiso = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        contexto.ComponentesUI.Add(componente);
        contexto.Permisos.Add(permiso);
        await contexto.SaveChangesAsync();

        var relacion = new ComponenteUiPermiso(
            idComponenteUI: componente.IdComponenteUI,
            idPermiso: permiso.IdPermiso,
            permitido: true,
            usuarioAuditoria: "test");

        contexto.ComponenteUiPermisos.Add(relacion);
        await contexto.SaveChangesAsync();

        // Act
        var resultado = await repositorio.ObtenerPorPermisoAsync(permiso.IdPermiso, CancellationToken.None);

        // Assert
        var lista = resultado.ToList();
        Assert.Single(lista);
        Assert.Equal(componente.IdComponenteUI, lista[0].IdComponenteUI);
        Assert.Equal(permiso.IdPermiso, lista[0].IdPermiso);
    }

    [Fact]
    public async Task ObtenerPorComponenteYPermisoAsync_ConRelacionExistente_DeberiaRetornarRelacion()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUiPermisoRepositorio(contexto);

        var componente = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP1",
            NombreComponente: "Componente 1",
            Ruta: "/ruta1",
            Icono: "icon1",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        var permiso = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        contexto.ComponentesUI.Add(componente);
        contexto.Permisos.Add(permiso);
        await contexto.SaveChangesAsync();

        var relacion = new ComponenteUiPermiso(
            idComponenteUI: componente.IdComponenteUI,
            idPermiso: permiso.IdPermiso,
            permitido: true,
            usuarioAuditoria: "test");

        contexto.ComponenteUiPermisos.Add(relacion);
        await contexto.SaveChangesAsync();

        // Act
        var resultado = await repositorio.ObtenerPorComponenteYPermisoAsync(
            componente.IdComponenteUI,
            permiso.IdPermiso,
            CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(componente.IdComponenteUI, resultado.IdComponenteUI);
        Assert.Equal(permiso.IdPermiso, resultado.IdPermiso);
    }

    [Fact]
    public async Task ObtenerPorComponenteYPermisoAsync_ConRelacionNoExistente_DeberiaRetornarNull()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUiPermisoRepositorio(contexto);

        // Act
        var resultado = await repositorio.ObtenerPorComponenteYPermisoAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            CancellationToken.None);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public async Task CrearAsync_DeberiaCrearRelacion()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUiPermisoRepositorio(contexto);

        var componente = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP1",
            NombreComponente: "Componente 1",
            Ruta: "/ruta1",
            Icono: "icon1",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        var permiso = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        contexto.ComponentesUI.Add(componente);
        contexto.Permisos.Add(permiso);
        await contexto.SaveChangesAsync();

        var relacion = new ComponenteUiPermiso(
            idComponenteUI: componente.IdComponenteUI,
            idPermiso: permiso.IdPermiso,
            permitido: true,
            usuarioAuditoria: "test");

        // Act
        var resultado = await repositorio.CrearAsync(relacion, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotEqual(Guid.Empty, resultado.IdComponenteUiPermiso);
        var enDb = await contexto.ComponenteUiPermisos.FindAsync(resultado.IdComponenteUiPermiso);
        Assert.NotNull(enDb);
    }

    [Fact]
    public async Task ActualizarAsync_DeberiaActualizarRelacion()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUiPermisoRepositorio(contexto);

        var componente = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP1",
            NombreComponente: "Componente 1",
            Ruta: "/ruta1",
            Icono: "icon1",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        var permiso = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        contexto.ComponentesUI.Add(componente);
        contexto.Permisos.Add(permiso);
        await contexto.SaveChangesAsync();

        var relacion = new ComponenteUiPermiso(
            idComponenteUI: componente.IdComponenteUI,
            idPermiso: permiso.IdPermiso,
            permitido: true,
            usuarioAuditoria: "test");

        contexto.ComponenteUiPermisos.Add(relacion);
        await contexto.SaveChangesAsync();

        relacion.CambiarPermiso(false, "test");

        // Act
        await repositorio.ActualizarAsync(relacion, CancellationToken.None);

        // Assert
        var actualizado = await contexto.ComponenteUiPermisos.FindAsync(relacion.IdComponenteUiPermiso);
        Assert.NotNull(actualizado);
        Assert.False(actualizado.Permitido);
    }

    [Fact]
    public async Task EliminarAsync_DeberiaEliminarRelacion()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new ComponenteUiPermisoRepositorio(contexto);

        var componente = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "COMP1",
            NombreComponente: "Componente 1",
            Ruta: "/ruta1",
            Icono: "icon1",
            Orden: 1,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "test"));

        var permiso = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        contexto.ComponentesUI.Add(componente);
        contexto.Permisos.Add(permiso);
        await contexto.SaveChangesAsync();

        var relacion = new ComponenteUiPermiso(
            idComponenteUI: componente.IdComponenteUI,
            idPermiso: permiso.IdPermiso,
            permitido: true,
            usuarioAuditoria: "test");

        contexto.ComponenteUiPermisos.Add(relacion);
        await contexto.SaveChangesAsync();

        // Act
        await repositorio.EliminarAsync(relacion, CancellationToken.None);

        // Assert
        var eliminado = await contexto.ComponenteUiPermisos.FindAsync(relacion.IdComponenteUiPermiso);
        Assert.Null(eliminado);
    }
}
