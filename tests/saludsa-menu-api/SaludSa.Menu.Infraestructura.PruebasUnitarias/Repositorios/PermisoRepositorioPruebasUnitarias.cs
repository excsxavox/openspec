using Microsoft.EntityFrameworkCore;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Infraestructura.Persistencia;
using SaludSa.Menu.Infraestructura.Repositorios;

namespace SaludSa.Menu.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="PermisoRepositorio"/>.
/// </summary>
public class PermisoRepositorioPruebasUnitarias
{
    private MenuContextoDb CrearContexto()
    {
        var options = new DbContextOptionsBuilder<MenuContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new MenuContextoDb(options);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_ConIdExistente_DeberiaRetornarPermiso()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new PermisoRepositorio(contexto);

        var permiso = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: "/api/usuarios",
            descripcionPermiso: "Permiso para leer usuarios",
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        contexto.Permisos.Add(permiso);
        await contexto.SaveChangesAsync();

        // Act
        var resultado = await repositorio.ObtenerPorIdAsync(permiso.IdPermiso, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(permiso.IdPermiso, resultado.IdPermiso);
        Assert.Equal("USUARIO", resultado.CodigoRecurso);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_ConIdNoExistente_DeberiaRetornarNull()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new PermisoRepositorio(contexto);

        // Act
        var resultado = await repositorio.ObtenerPorIdAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorIdsAsync_ConIdsExistentes_DeberiaRetornarPermisos()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new PermisoRepositorio(contexto);

        var permiso1 = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        var permiso2 = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "CREAR",
            nombreAccion: "Crear",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        contexto.Permisos.AddRange(permiso1, permiso2);
        await contexto.SaveChangesAsync();

        var ids = new[] { permiso1.IdPermiso, permiso2.IdPermiso };

        // Act
        var resultado = await repositorio.ObtenerPorIdsAsync(ids, CancellationToken.None);

        // Assert
        var lista = resultado.ToList();
        Assert.Equal(2, lista.Count);
        Assert.Contains(lista, p => p.IdPermiso == permiso1.IdPermiso);
        Assert.Contains(lista, p => p.IdPermiso == permiso2.IdPermiso);
    }

    [Fact]
    public async Task ObtenerTodosActivosAsync_DeberiaRetornarSoloActivos()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new PermisoRepositorio(contexto);

        var permisoActivo = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        var permisoInactivo = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "ELIMINAR",
            nombreAccion: "Eliminar",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");
        permisoInactivo.Eliminar("test");

        contexto.Permisos.AddRange(permisoActivo, permisoInactivo);
        await contexto.SaveChangesAsync();

        // Act
        var resultado = await repositorio.ObtenerTodosActivosAsync(CancellationToken.None);

        // Assert
        var lista = resultado.ToList();
        Assert.Single(lista);
        Assert.Equal(permisoActivo.IdPermiso, lista[0].IdPermiso);
    }

    [Fact]
    public async Task ObtenerPorCodigoRecursoAsync_DeberiaRetornarPermisosDelRecurso()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new PermisoRepositorio(contexto);

        var permisoUsuario = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        var permisoOtro = new Permiso(
            codigoRecurso: "OTRO",
            nombreRecurso: "Otro",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        contexto.Permisos.AddRange(permisoUsuario, permisoOtro);
        await contexto.SaveChangesAsync();

        // Act
        var resultado = await repositorio.ObtenerPorCodigoRecursoAsync("USUARIO", CancellationToken.None);

        // Assert
        var lista = resultado.ToList();
        Assert.Single(lista);
        Assert.Equal(permisoUsuario.IdPermiso, lista[0].IdPermiso);
    }

    [Fact]
    public async Task CrearAsync_DeberiaCrearPermiso()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new PermisoRepositorio(contexto);

        var permiso = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        // Act
        var resultado = await repositorio.CrearAsync(permiso, CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.NotEqual(Guid.Empty, resultado.IdPermiso);
        var enDb = await contexto.Permisos.FindAsync(resultado.IdPermiso);
        Assert.NotNull(enDb);
    }

    [Fact]
    public async Task ActualizarAsync_DeberiaActualizarPermiso()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new PermisoRepositorio(contexto);

        var permiso = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        contexto.Permisos.Add(permiso);
        await contexto.SaveChangesAsync();

        permiso.Actualizar(
            nombreRecurso: "Usuario Actualizado",
            nombreAccion: "Leer Actualizado",
            api: "/api/usuarios",
            descripcionPermiso: "Nueva descripción",
            soloRequiereAutenticacion: true,
            usuarioAuditoria: "test");

        // Act
        await repositorio.ActualizarAsync(permiso, CancellationToken.None);

        // Assert
        var actualizado = await contexto.Permisos.FindAsync(permiso.IdPermiso);
        Assert.NotNull(actualizado);
        Assert.Equal("Usuario Actualizado", actualizado.NombreRecurso);
    }

    [Fact]
    public async Task ExistePorCodigoRecursoYAccionAsync_ConPermisoExistente_DeberiaRetornarTrue()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new PermisoRepositorio(contexto);

        var permiso = new Permiso(
            codigoRecurso: "USUARIO",
            nombreRecurso: "Usuario",
            codigoAccion: "LEER",
            nombreAccion: "Leer",
            api: null,
            descripcionPermiso: null,
            soloRequiereAutenticacion: false,
            usuarioAuditoria: "test");

        contexto.Permisos.Add(permiso);
        await contexto.SaveChangesAsync();

        // Act
        var resultado = await repositorio.ExistePorCodigoRecursoYAccionAsync("USUARIO", "LEER", CancellationToken.None);

        // Assert
        Assert.True(resultado);
    }

    [Fact]
    public async Task ExistePorCodigoRecursoYAccionAsync_ConPermisoNoExistente_DeberiaRetornarFalse()
    {
        // Arrange
        using var contexto = CrearContexto();
        var repositorio = new PermisoRepositorio(contexto);

        // Act
        var resultado = await repositorio.ExistePorCodigoRecursoYAccionAsync("NOEXISTE", "NOEXISTE", CancellationToken.None);

        // Assert
        Assert.False(resultado);
    }
}
