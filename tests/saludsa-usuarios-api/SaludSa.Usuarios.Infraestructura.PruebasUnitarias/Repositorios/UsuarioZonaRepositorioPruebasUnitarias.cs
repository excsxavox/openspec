using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using SaludSa.Usuarios.Infraestructura.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="UsuarioZonaRepositorio"/>.
/// Utiliza base de datos en memoria.
/// </summary>
public class UsuarioZonaRepositorioPruebasUnitarias
{
    private static UsuarioContextoDb CrearContextoEnMemoria()
    {
        var opciones = new DbContextOptionsBuilder<UsuarioContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new UsuarioContextoDb(opciones);
    }

    private static UsuarioZona CrearUsuarioZona(Guid idUsuario, Guid idZona, string usuarioAuditoria = "test")
    {
        return new UsuarioZona(idUsuario, idZona, usuarioAuditoria);
    }

    [Fact]
    public async Task ObtenerPorUsuarioAsync_CuandoExisteYEstaActivo_DeberiaRetornarUsuarioZona()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var uz = CrearUsuarioZona(idUsuario, idZona);
        contexto.UsuarioZonas.Add(uz);
        await contexto.SaveChangesAsync();
        var repositorio = new UsuarioZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorUsuarioAsync(idUsuario, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(idUsuario, resultado.IdUsuario);
        Assert.Equal(idZona, resultado.IdZona);
    }

    [Fact]
    public async Task ObtenerPorUsuarioAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorUsuarioAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorUsuarioYZonaAsync_CuandoExiste_DeberiaRetornarUsuarioZona()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var uz = CrearUsuarioZona(idUsuario, idZona);
        contexto.UsuarioZonas.Add(uz);
        await contexto.SaveChangesAsync();
        var repositorio = new UsuarioZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorUsuarioYZonaAsync(idUsuario, idZona, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(idUsuario, resultado.IdUsuario);
        Assert.Equal(idZona, resultado.IdZona);
    }

    [Fact]
    public async Task ObtenerPorUsuarioYZonaAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorUsuarioYZonaAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task AgregarAsync_DeberiaPersistirUsuarioZona()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioZonaRepositorio(contexto);
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var uz = CrearUsuarioZona(idUsuario, idZona);

        await repositorio.AgregarAsync(uz, CancellationToken.None);
        await repositorio.GuardarCambiosAsync(CancellationToken.None);

        var obtenido = await repositorio.ObtenerPorUsuarioYZonaAsync(idUsuario, idZona, CancellationToken.None);
        Assert.NotNull(obtenido);
    }

    [Fact]
    public async Task ActualizarAsync_DeberiaMarcarEntidadModificada()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idUsuario = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var uz = CrearUsuarioZona(idUsuario, idZona);
        contexto.UsuarioZonas.Add(uz);
        await contexto.SaveChangesAsync();
        uz.Desactivar("test");
        var repositorio = new UsuarioZonaRepositorio(contexto);

        await repositorio.ActualizarAsync(uz, CancellationToken.None);
        await repositorio.GuardarCambiosAsync(CancellationToken.None);

        var obtenido = await repositorio.ObtenerPorUsuarioAsync(idUsuario, CancellationToken.None);
        Assert.Null(obtenido);
    }
}
