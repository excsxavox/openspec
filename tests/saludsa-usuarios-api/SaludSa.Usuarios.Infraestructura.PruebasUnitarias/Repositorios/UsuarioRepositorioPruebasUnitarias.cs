using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using SaludSa.Usuarios.Infraestructura.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="UsuarioRepositorio"/>.
/// Utiliza base de datos en memoria.
/// </summary>
public class UsuarioRepositorioPruebasUnitarias
{
    private static UsuarioContextoDb CrearContextoEnMemoria()
    {
        var opciones = new DbContextOptionsBuilder<UsuarioContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new UsuarioContextoDb(opciones);
    }

    private static Usuario CrearUsuario(Guid idCompania, string correo = "test@test.com", string nombre = "Nombre", string apellido = "Apellido")
    {
        return new Usuario(correo, nombre, apellido, TipoUsuario.Interno, idCompania);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoUsuarioExiste_DeberiaRetornarUsuario()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var usuario = CrearUsuario(idCompania);
        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(usuario.IdUsuario, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(usuario.IdUsuario, resultado.IdUsuario);
        Assert.Equal("test@test.com", resultado.Correo);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoUsuarioNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorCorreoAsync_CuandoExiste_DeberiaRetornarUsuario()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var usuario = CrearUsuario(idCompania, "unico@mail.com");
        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCorreoAsync("unico@mail.com", CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal("unico@mail.com", resultado.Correo);
    }

    [Fact]
    public async Task ObtenerPorCorreoAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCorreoAsync("noexiste@mail.com", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorCompaniaAsync_DeberiaRetornarSoloActivosDeEsaCompania()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var u1 = CrearUsuario(idCompania, "a@b.com");
        var u2 = CrearUsuario(idCompania, "b@b.com");
        u2.Desactivar();
        contexto.Usuarios.AddRange(u1, u2);
        await contexto.SaveChangesAsync();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCompaniaAsync(idCompania, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("a@b.com", resultado[0].Correo);
    }

    [Fact]
    public async Task ExistePorCorreoAsync_CuandoExiste_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var usuario = CrearUsuario(idCompania, "existente@mail.com");
        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ExistePorCorreoAsync("existente@mail.com", CancellationToken.None);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExistePorCorreoAsync_CuandoNoExiste_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ExistePorCorreoAsync("noexiste@mail.com", CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ExistePorIdentificacionAsync_CuandoExiste_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var usuario = CrearUsuario(idCompania, "x@b.com");
        usuario.ActualizarDocumento("999888777");
        contexto.Usuarios.Add(usuario);
        await contexto.SaveChangesAsync();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ExistePorIdentificacionAsync("999888777", CancellationToken.None);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExistePorIdentificacionAsync_CuandoNoExiste_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ExistePorIdentificacionAsync("000000000", CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task AgregarAsync_DeberiaPersistirUsuario()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioRepositorio(contexto);
        var idCompania = Guid.NewGuid();
        var usuario = CrearUsuario(idCompania, "nuevo@mail.com");

        await repositorio.AgregarAsync(usuario, CancellationToken.None);
        await repositorio.GuardarCambiosAsync(CancellationToken.None);

        var obtenido = await repositorio.ObtenerPorCorreoAsync("nuevo@mail.com", CancellationToken.None);
        Assert.NotNull(obtenido);
    }

    [Fact]
    public async Task ObtenerConPaginacionAsync_DeberiaRetornarPaginadoYTotal()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        contexto.Usuarios.AddRange(
            CrearUsuario(idCompania, "1@b.com"),
            CrearUsuario(idCompania, "2@b.com"),
            CrearUsuario(idCompania, "3@b.com"));
        await contexto.SaveChangesAsync();
        var repositorio = new UsuarioRepositorio(contexto);
        var opciones = new ObtenerUsuariosOpciones(1, 2, idCompania);

        var (usuarios, total) = await repositorio.ObtenerConPaginacionAsync(opciones, CancellationToken.None);

        Assert.Equal(2, usuarios.Count);
        Assert.Equal(3, total);
    }

    [Fact]
    public async Task ObtenerPorLugaresAsync_ConListaVacia_DeberiaRetornarListaVacia()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorLugaresAsync(Guid.NewGuid(), new List<Guid>(), CancellationToken.None);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerPorLugaresAsync_ConListaNull_DeberiaRetornarListaVacia()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorLugaresAsync(Guid.NewGuid(), null!, CancellationToken.None);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerPorUsuariosYLugaresAsync_ConListaUsuariosVacia_DeberiaRetornarListaVacia()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new UsuarioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorUsuariosYLugaresAsync(
            Guid.NewGuid(),
            new List<Guid>(),
            new List<Guid> { Guid.NewGuid() },
            CancellationToken.None);

        Assert.Empty(resultado);
    }
}
