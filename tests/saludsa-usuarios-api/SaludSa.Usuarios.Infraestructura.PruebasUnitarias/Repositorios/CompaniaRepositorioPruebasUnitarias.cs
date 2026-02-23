using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using SaludSa.Usuarios.Infraestructura.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="CompaniaRepositorio"/>.
/// Utiliza base de datos en memoria.
/// </summary>
public class CompaniaRepositorioPruebasUnitarias
{
    private static UsuarioContextoDb CrearContextoEnMemoria()
    {
        var opciones = new DbContextOptionsBuilder<UsuarioContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new UsuarioContextoDb(opciones);
    }

    private static Compania CrearCompania(string? codigo, string razonSocial, TipoUsuario tipo = TipoUsuario.Interno)
    {
        return new Compania(codigo, razonSocial, tipo, "test");
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoCompaniaExiste_DeberiaRetornarCompania()
    {
        await using var contexto = CrearContextoEnMemoria();
        var compania = CrearCompania("COD01", "Compañía Prueba");
        contexto.Companias.Add(compania);
        await contexto.SaveChangesAsync();
        var repositorio = new CompaniaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(compania.IdCompania, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(compania.IdCompania, resultado.IdCompania);
        Assert.Equal("COD01", resultado.CodigoCompania);
        Assert.Equal("Compañía Prueba", resultado.RazonSocial);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoCompaniaNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new CompaniaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorCodigoAsync_CuandoExiste_DeberiaRetornarCompania()
    {
        await using var contexto = CrearContextoEnMemoria();
        var compania = CrearCompania("ANDINA", "Andina SA");
        contexto.Companias.Add(compania);
        await contexto.SaveChangesAsync();
        var repositorio = new CompaniaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCodigoAsync("ANDINA", CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal("ANDINA", resultado.CodigoCompania);
    }

    [Fact]
    public async Task ObtenerPorCodigoAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new CompaniaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCodigoAsync("NOEXISTE", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerActivasAsync_DeberiaRetornarSoloActivasOrdenadasPorRazonSocial()
    {
        await using var contexto = CrearContextoEnMemoria();
        var c1 = CrearCompania("A", "Alfa");
        var c2 = CrearCompania("B", "Beta");
        var c3 = CrearCompania("C", "Gamma");
        c3.Desactivar("test");
        contexto.Companias.AddRange(c1, c2, c3);
        await contexto.SaveChangesAsync();
        var repositorio = new CompaniaRepositorio(contexto);

        var resultado = await repositorio.ObtenerActivasAsync(CancellationToken.None);

        Assert.Equal(2, resultado.Count);
        Assert.Equal("Alfa", resultado[0].RazonSocial);
        Assert.Equal("Beta", resultado[1].RazonSocial);
    }

    [Fact]
    public async Task ObtenerConPaginacionAsync_SinFiltros_DeberiaRetornarPaginado()
    {
        await using var contexto = CrearContextoEnMemoria();
        contexto.Companias.AddRange(
            CrearCompania("1", "Uno"),
            CrearCompania("2", "Dos"),
            CrearCompania("3", "Tres"));
        await contexto.SaveChangesAsync();
        var repositorio = new CompaniaRepositorio(contexto);

        var (companias, total) = await repositorio.ObtenerConPaginacionAsync(1, 2, null, null, CancellationToken.None);

        Assert.Equal(2, companias.Count);
        Assert.Equal(3, total);
    }

    [Fact]
    public async Task ObtenerConPaginacionAsync_ConTerminoBusqueda_DeberiaFiltrar()
    {
        await using var contexto = CrearContextoEnMemoria();
        contexto.Companias.AddRange(
            CrearCompania("X", "Exportadora"),
            CrearCompania("Y", "Importadora"));
        await contexto.SaveChangesAsync();
        var repositorio = new CompaniaRepositorio(contexto);

        var (companias, total) = await repositorio.ObtenerConPaginacionAsync(1, 10, "Export", null, CancellationToken.None);

        Assert.Single(companias);
        Assert.Equal(1, total);
        Assert.Equal("Exportadora", companias[0].RazonSocial);
    }

    [Fact]
    public async Task AgregarAsync_DeberiaAgregarAlContexto()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new CompaniaRepositorio(contexto);
        var compania = CrearCompania("NUEVA", "Nueva Compañía");

        await repositorio.AgregarAsync(compania, CancellationToken.None);
        var guardados = await repositorio.GuardarCambiosAsync(CancellationToken.None);

        Assert.True(guardados >= 1);
        var obtenida = await repositorio.ObtenerPorCodigoAsync("NUEVA", CancellationToken.None);
        Assert.NotNull(obtenida);
    }

    [Fact]
    public async Task ActualizarAsync_DeberiaMarcarEntidadModificada()
    {
        await using var contexto = CrearContextoEnMemoria();
        var compania = CrearCompania("UPD", "Original");
        contexto.Companias.Add(compania);
        await contexto.SaveChangesAsync();
        compania.Actualizar("Actualizada", TipoUsuario.Externo, "test");
        var repositorio = new CompaniaRepositorio(contexto);

        await repositorio.ActualizarAsync(compania, CancellationToken.None);
        await repositorio.GuardarCambiosAsync(CancellationToken.None);

        var obtenida = await repositorio.ObtenerPorIdAsync(compania.IdCompania, CancellationToken.None);
        Assert.NotNull(obtenida);
        Assert.Equal("Actualizada", obtenida.RazonSocial);
    }

    [Fact]
    public async Task ExistePorCodigoAsync_CuandoExiste_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var compania = CrearCompania("EXIST", "Existente");
        contexto.Companias.Add(compania);
        await contexto.SaveChangesAsync();
        var repositorio = new CompaniaRepositorio(contexto);

        var resultado = await repositorio.ExistePorCodigoAsync("EXIST", CancellationToken.None);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExistePorCodigoAsync_CuandoNoExiste_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new CompaniaRepositorio(contexto);

        var resultado = await repositorio.ExistePorCodigoAsync("NOEX", CancellationToken.None);

        Assert.False(resultado);
    }
}
