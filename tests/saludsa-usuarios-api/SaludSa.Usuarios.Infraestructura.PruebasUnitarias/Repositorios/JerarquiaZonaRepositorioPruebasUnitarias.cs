using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using SaludSa.Usuarios.Infraestructura.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="JerarquiaZonaRepositorio"/>.
/// Utiliza base de datos en memoria.
/// </summary>
public class JerarquiaZonaRepositorioPruebasUnitarias
{
    private static UsuarioContextoDb CrearContextoEnMemoria()
    {
        var opciones = new DbContextOptionsBuilder<UsuarioContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new UsuarioContextoDb(opciones);
    }

    private static JerarquiaZona CrearZona(
        Guid idCompania,
        Guid? idZonaPadre = null,
        string nombreZona = "Zona Test",
        int nivel = 0)
    {
        return new JerarquiaZona(
            idCompania,
            idZonaPadre,
            "ZONA",
            nombreZona,
            "/ruta",
            nivel,
            "test");
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoZonaExiste_DeberiaRetornarZona()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania, null, "Norte");
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(zona.IdZona, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(zona.IdZona, resultado.IdZona);
        Assert.Equal("Norte", resultado.NombreZona);
        Assert.Equal(idCompania, resultado.IdCompania);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoZonaNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivaAsync_CuandoExisteYActiva_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivaAsync(zona.IdZona, CancellationToken.None);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivaAsync_CuandoExisteYInactiva_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        zona.Desactivar("test");
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivaAsync(zona.IdZona, CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivaAsync_CuandoNoExiste_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivaAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ObtenerPorCompaniaAsync_DeberiaRetornarSoloActivasDeEsaCompania()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var z1 = CrearZona(idCompania, null, "A", 0);
        var z2 = CrearZona(idCompania, null, "B", 0);
        z2.Desactivar("test");
        contexto.JerarquiaZonas.AddRange(z1, z2);
        await contexto.SaveChangesAsync();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCompaniaAsync(idCompania, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("A", resultado[0].NombreZona);
    }

    [Fact]
    public async Task ObtenerPorCompaniaAsync_CuandoOtraCompania_DeberiaNoIncluirSusZonas()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania1 = Guid.NewGuid();
        var idCompania2 = Guid.NewGuid();
        var z1 = CrearZona(idCompania1, null, "Zona1");
        contexto.JerarquiaZonas.Add(z1);
        await contexto.SaveChangesAsync();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCompaniaAsync(idCompania2, CancellationToken.None);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerHijosAsync_DeberiaRetornarZonasHijasActivas()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var raiz = CrearZona(idCompania, null, "Raíz", 0);
        var hijo = CrearZona(idCompania, raiz.IdZona, "Hijo", 1);
        contexto.JerarquiaZonas.AddRange(raiz, hijo);
        await contexto.SaveChangesAsync();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerHijosAsync(raiz.IdZona, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("Hijo", resultado[0].NombreZona);
        Assert.Equal(raiz.IdZona, resultado[0].IdZonaPadre);
    }

    [Fact]
    public async Task ObtenerRaicesPorCompaniaAsync_DeberiaRetornarSoloRaicesActivas()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var raiz = CrearZona(idCompania, null, "Raíz", 0);
        var hijo = CrearZona(idCompania, raiz.IdZona, "Hijo", 1);
        contexto.JerarquiaZonas.AddRange(raiz, hijo);
        await contexto.SaveChangesAsync();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerRaicesPorCompaniaAsync(idCompania, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("Raíz", resultado[0].NombreZona);
        Assert.Null(resultado[0].IdZonaPadre);
    }

    [Fact]
    public async Task ObtenerPorIdAffinityAsync_CuandoExiste_DeberiaRetornarZona()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        zona.EstablecerIdAffinity(100, "test");
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAffinityAsync(100, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(zona.IdZona, resultado.IdZona);
        Assert.Equal(100, resultado.IdAffinity);
    }

    [Fact]
    public async Task ObtenerPorIdAffinityAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAffinityAsync(999, CancellationToken.None);

        Assert.Null(resultado);
    }
}
