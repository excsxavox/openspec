using Microsoft.EntityFrameworkCore;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Infraestructura.Persistencia;
using SaludSa.Perfil.Infraestructura.Repositorios;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="RepositorioUsuarioPerfil"/>.
/// </summary>
public class RepositorioUsuarioPerfilPruebasUnitarias
{
    [Fact]
    public async Task ObtenerPerfilActivoPorUsuarioAsync_DeberiaRetornarAsignacionVigente()
    {
        await using var contexto = CrearContexto();
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), null, "tester");
        var idUsuario = Guid.NewGuid();
        contexto.Perfiles.Add(perfil);
        contexto.UsuarioPerfiles.Add(new PerfilUsuario(
            idUsuario,
            perfil.IdPerfil,
            perfil.IdCompania,
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(1),
            "tester"));
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioUsuarioPerfil(contexto);
        var resultado = await repositorio.ObtenerPerfilActivoPorUsuarioAsync(idUsuario, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(idUsuario, resultado!.IdUsuario);
    }

    [Fact]
    public async Task AsignarPerfilAUsuarioAsync_DeberiaDesactivarAnterioresYCrearNuevo()
    {
        await using var contexto = CrearContexto();
        var perfilAnterior = new PerfilEntidad("A", "Anterior", Guid.NewGuid(), null, "tester");
        var perfilNuevo = new PerfilEntidad("N", "Nuevo", perfilAnterior.IdCompania, null, "tester");
        var idUsuario = Guid.NewGuid();

        contexto.Perfiles.AddRange(perfilAnterior, perfilNuevo);
        contexto.UsuarioPerfiles.Add(new PerfilUsuario(
            idUsuario,
            perfilAnterior.IdPerfil,
            perfilAnterior.IdCompania,
            DateTime.UtcNow.AddDays(-2),
            null,
            "tester"));
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioUsuarioPerfil(contexto);
        await repositorio.AsignarPerfilAUsuarioAsync(idUsuario, perfilNuevo.IdPerfil, perfilNuevo.IdCompania, CancellationToken.None);

        var asignaciones = await contexto.UsuarioPerfiles.Where(x => x.IdUsuario == idUsuario).ToListAsync();
        Assert.Equal(2, asignaciones.Count);
        Assert.Single(asignaciones, x => x.Activo);
        Assert.Equal(perfilNuevo.IdPerfil, asignaciones.Single(x => x.Activo).IdPerfil);
    }

    [Fact]
    public async Task ObtenerUsuariosPorPerfilAsync_DeberiaRetornarUsuariosDistinct()
    {
        await using var contexto = CrearContexto();
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), null, "tester");
        var usuarioUno = Guid.NewGuid();
        var usuarioDos = Guid.NewGuid();

        contexto.Perfiles.Add(perfil);
        contexto.UsuarioPerfiles.AddRange(
            new PerfilUsuario(usuarioUno, perfil.IdPerfil, perfil.IdCompania, DateTime.UtcNow.AddDays(-1), null, "tester"),
            new PerfilUsuario(usuarioDos, perfil.IdPerfil, perfil.IdCompania, DateTime.UtcNow.AddDays(-1), null, "tester"));
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioUsuarioPerfil(contexto);
        var resultado = await repositorio.ObtenerUsuariosPorPerfilAsync(perfil.IdPerfil, CancellationToken.None);

        Assert.Equal(2, resultado.Count);
    }

    [Fact]
    public async Task ObtenerPerfilesPorUsuarioAsync_DeberiaRetornarSoloActivos()
    {
        await using var contexto = CrearContexto();
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), null, "tester");
        var idUsuario = Guid.NewGuid();
        var asignacionActiva = new PerfilUsuario(
            idUsuario,
            perfil.IdPerfil,
            perfil.IdCompania,
            DateTime.UtcNow.AddDays(-2),
            null,
            "tester");
        var asignacionInactiva = new PerfilUsuario(
            idUsuario,
            perfil.IdPerfil,
            perfil.IdCompania,
            DateTime.UtcNow.AddDays(-4),
            null,
            "tester");
        asignacionInactiva.Eliminar("tester");

        contexto.Perfiles.Add(perfil);
        contexto.UsuarioPerfiles.AddRange(asignacionActiva, asignacionInactiva);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioUsuarioPerfil(contexto);
        var resultado = await repositorio.ObtenerPerfilesPorUsuarioAsync(idUsuario, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal(asignacionActiva.IdUsuarioPerfil, resultado[0].IdUsuarioPerfil);
    }

    [Fact]
    public async Task CrearAsync_DeberiaPersistirAsignacion()
    {
        await using var contexto = CrearContexto();
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), null, "tester");
        var idUsuario = Guid.NewGuid();
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioUsuarioPerfil(contexto);
        var asignacion = new PerfilUsuario(
            idUsuario,
            perfil.IdPerfil,
            perfil.IdCompania,
            DateTime.UtcNow.AddDays(-1),
            null,
            "tester");

        var resultado = await repositorio.CrearAsync(asignacion, CancellationToken.None);

        Assert.Equal(idUsuario, resultado.IdUsuario);
        Assert.Equal(1, await contexto.UsuarioPerfiles.CountAsync());
    }

    [Fact]
    public async Task ActualizarPerfilUsuarioAsync_DeberiaReemplazarPerfilActivo()
    {
        await using var contexto = CrearContexto();
        var perfilAnterior = new PerfilEntidad("A", "Anterior", Guid.NewGuid(), null, "tester");
        var perfilNuevo = new PerfilEntidad("N", "Nuevo", perfilAnterior.IdCompania, null, "tester");
        var idUsuario = Guid.NewGuid();

        contexto.Perfiles.AddRange(perfilAnterior, perfilNuevo);
        contexto.UsuarioPerfiles.Add(new PerfilUsuario(
            idUsuario,
            perfilAnterior.IdPerfil,
            perfilAnterior.IdCompania,
            DateTime.UtcNow.AddDays(-3),
            null,
            "tester"));
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioUsuarioPerfil(contexto);
        await repositorio.ActualizarPerfilUsuarioAsync(idUsuario, perfilNuevo.IdPerfil, perfilNuevo.IdCompania, CancellationToken.None);

        var perfiles = await contexto.UsuarioPerfiles.Where(x => x.IdUsuario == idUsuario).ToListAsync();
        Assert.Equal(2, perfiles.Count);
        Assert.Single(perfiles, x => x.Activo);
        Assert.Equal(perfilNuevo.IdPerfil, perfiles.Single(x => x.Activo).IdPerfil);
    }

    private static PerfilContextoDb CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<PerfilContextoDb>()
            .UseInMemoryDatabase($"perfil-db-{Guid.NewGuid()}")
            .Options;

        return new PerfilContextoDb(opciones);
    }
}
