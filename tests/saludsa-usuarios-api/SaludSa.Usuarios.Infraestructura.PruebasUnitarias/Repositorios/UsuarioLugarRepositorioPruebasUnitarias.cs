using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using SaludSa.Usuarios.Infraestructura.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="UsuarioLugarRepositorio"/>.
/// Utiliza base de datos en memoria.
/// </summary>
public class UsuarioLugarRepositorioPruebasUnitarias
{
    private static UsuarioContextoDb CrearContextoEnMemoria()
    {
        var opciones = new DbContextOptionsBuilder<UsuarioContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new UsuarioContextoDb(opciones);
    }

    private static UsuarioLugar CrearUsuarioLugar(Guid idUsuario, Guid idLugar, string usuarioAuditoria = "test")
    {
        return new UsuarioLugar(idUsuario, idLugar, usuarioAuditoria);
    }

    [Fact]
    public async Task ObtenerPorUsuarioAsync_CuandoTieneLugares_DeberiaRetornarLista()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idUsuario = Guid.NewGuid();
        var idLugar1 = Guid.NewGuid();
        var idLugar2 = Guid.NewGuid();
        contexto.UsuarioLugares.AddRange(
            CrearUsuarioLugar(idUsuario, idLugar1),
            CrearUsuarioLugar(idUsuario, idLugar2));
        await contexto.SaveChangesAsync();
        var repositorio = new UsuarioLugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorUsuarioAsync(idUsuario, CancellationToken.None);

        Assert.Equal(2, resultado.Count);
    }

    [Fact]
    public async Task ObtenerPorUsuarioAsync_CuandoNoTieneLugares_DeberiaRetornarListaVacia()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioLugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorUsuarioAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerPorUsuarioYLugarAsync_CuandoExiste_DeberiaRetornarUsuarioLugar()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idUsuario = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var ul = CrearUsuarioLugar(idUsuario, idLugar);
        contexto.UsuarioLugares.Add(ul);
        await contexto.SaveChangesAsync();
        var repositorio = new UsuarioLugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorUsuarioYLugarAsync(idUsuario, idLugar, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(idUsuario, resultado.IdUsuario);
        Assert.Equal(idLugar, resultado.IdLugar);
    }

    [Fact]
    public async Task ObtenerPorUsuarioYLugarAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioLugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorUsuarioYLugarAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task AgregarAsync_DeberiaPersistirUsuarioLugar()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioLugarRepositorio(contexto);
        var idUsuario = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var ul = CrearUsuarioLugar(idUsuario, idLugar);

        await repositorio.AgregarAsync(ul, CancellationToken.None);
        await repositorio.GuardarCambiosAsync(CancellationToken.None);

        var obtenido = await repositorio.ObtenerPorUsuarioYLugarAsync(idUsuario, idLugar, CancellationToken.None);
        Assert.NotNull(obtenido);
    }

    [Fact]
    public async Task AgregarRangoAsync_DeberiaPersistirVarios()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioLugarRepositorio(contexto);
        var idUsuario = Guid.NewGuid();
        var lista = new List<UsuarioLugar>
        {
            CrearUsuarioLugar(idUsuario, Guid.NewGuid()),
            CrearUsuarioLugar(idUsuario, Guid.NewGuid())
        };

        await repositorio.AgregarRangoAsync(lista, CancellationToken.None);
        await repositorio.GuardarCambiosAsync(CancellationToken.None);

        var resultado = await repositorio.ObtenerPorUsuarioAsync(idUsuario, CancellationToken.None);
        Assert.Equal(2, resultado.Count);
    }

    [Fact]
    public async Task ActualizarAsync_DeberiaMarcarEntidadModificada()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idUsuario = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var ul = CrearUsuarioLugar(idUsuario, idLugar);
        contexto.UsuarioLugares.Add(ul);
        await contexto.SaveChangesAsync();
        ul.Desactivar("test");
        var repositorio = new UsuarioLugarRepositorio(contexto);

        await repositorio.ActualizarAsync(ul, CancellationToken.None);
        await repositorio.GuardarCambiosAsync(CancellationToken.None);

        var obtenido = await repositorio.ObtenerPorUsuarioYLugarAsync(idUsuario, idLugar, CancellationToken.None);
        Assert.NotNull(obtenido);
    }
}
