using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using SaludSa.Usuarios.Infraestructura.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="JerarquiaZonaRepositorio"/>.
/// Utiliza base de datos en memoria para aislar las pruebas.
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

    private static (Compania Compania, CompaniaNegocio CompaniaNegocio, JerarquiaZona ZonaRaiz, JerarquiaZona ZonaHija) CrearDatosPrueba(
        UsuarioContextoDb contexto)
    {
        var compania = new Compania("COD01", "Compania Prueba", TipoUsuario.Interno, "test");
        var companiaNegocio = new CompaniaNegocio(
            compania.IdCompania,
            null,
            Guid.NewGuid(),
            "SPONSOR",
            "Sponsor Test",
            "test");
        companiaNegocio.EstablecerIdAffinity(100, "test");

        var zonaRaiz = new JerarquiaZona(
            companiaNegocio.IdTenant,
            null,
            "REGION",
            "Region Norte",
            "/raiz/1",
            0,
            "test");
        zonaRaiz.EstablecerIdAffinity(1, "test");

        var zonaHija = new JerarquiaZona(
            companiaNegocio.IdTenant,
            zonaRaiz.IdZona,
            "ZONA",
            "Zona A",
            "/raiz/1/2",
            1,
            "test");
        zonaHija.EstablecerIdAffinity(2, "test");

        contexto.Companias.Add(compania);
        contexto.CompaniaNegocios.Add(companiaNegocio);
        contexto.JerarquiaZonas.Add(zonaRaiz);
        contexto.JerarquiaZonas.Add(zonaHija);
        contexto.SaveChanges();

        return (compania, companiaNegocio, zonaRaiz, zonaHija);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoZonaExiste_DeberiaRetornarZona()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, zonaRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(zonaRaiz.IdZona);

        Assert.NotNull(resultado);
        Assert.Equal(zonaRaiz.IdZona, resultado.IdZona);
        Assert.Equal(zonaRaiz.NombreZona, resultado.NombreZona);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoZonaNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        CrearDatosPrueba(contexto);
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(Guid.NewGuid());

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivaAsync_CuandoZonaExisteYEstaActiva_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, zonaRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivaAsync(zonaRaiz.IdZona);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivaAsync_CuandoZonaNoExiste_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        CrearDatosPrueba(contexto);
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivaAsync(Guid.NewGuid());

        Assert.False(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivaAsync_CuandoZonaEstaInactiva_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, zonaRaiz, _) = CrearDatosPrueba(contexto);
        zonaRaiz.Desactivar("test");
        contexto.SaveChanges();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivaAsync(zonaRaiz.IdZona);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ObtenerPorCompaniaAsync_DeberiaRetornarZonasOrdenadas()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, companiaNegocio, zonaRaiz, zonaHija) = CrearDatosPrueba(contexto);
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCompaniaAsync(companiaNegocio.IdTenant);

        Assert.Equal(2, resultado.Count);
        Assert.Equal(zonaRaiz.IdZona, resultado[0].IdZona);
        Assert.Equal(zonaHija.IdZona, resultado[1].IdZona);
    }

    [Fact]
    public async Task ObtenerHijosAsync_DeberiaRetornarSoloZonasHijas()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, zonaRaiz, zonaHija) = CrearDatosPrueba(contexto);
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerHijosAsync(zonaRaiz.IdZona);

        Assert.Single(resultado);
        Assert.Equal(zonaHija.IdZona, resultado[0].IdZona);
    }

    [Fact]
    public async Task ObtenerRaicesPorCompaniaAsync_DeberiaRetornarSoloZonasSinPadre()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, companiaNegocio, zonaRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerRaicesPorCompaniaAsync(companiaNegocio.IdTenant);

        Assert.Single(resultado);
        Assert.Equal(zonaRaiz.IdZona, resultado[0].IdZona);
    }

    [Fact]
    public async Task ObtenerPorIdAffinityAsync_CuandoZonaExiste_DeberiaRetornarZona()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, zonaRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAffinityAsync(1);

        Assert.NotNull(resultado);
        Assert.Equal(zonaRaiz.IdZona, resultado.IdZona);
        Assert.Equal(1, resultado.IdAffinity);
    }

    [Fact]
    public async Task ObtenerPorIdAffinityAsync_CuandoZonaNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        CrearDatosPrueba(contexto);
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAffinityAsync(999);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorIdAffinityAsync_CuandoZonaEstaInactiva_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, zonaRaiz, _) = CrearDatosPrueba(contexto);
        zonaRaiz.Desactivar("test");
        contexto.SaveChanges();
        var repositorio = new JerarquiaZonaRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAffinityAsync(1);

        Assert.Null(resultado);
    }
}
