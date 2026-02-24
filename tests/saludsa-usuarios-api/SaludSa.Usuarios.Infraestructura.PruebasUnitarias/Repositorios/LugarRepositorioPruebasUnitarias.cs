using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using SaludSa.Usuarios.Infraestructura.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="LugarRepositorio"/>.
/// Utiliza base de datos en memoria para aislar las pruebas.
/// </summary>
public class LugarRepositorioPruebasUnitarias
{
    private static UsuarioContextoDb CrearContextoEnMemoria()
    {
        var opciones = new DbContextOptionsBuilder<UsuarioContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new UsuarioContextoDb(opciones);
    }

    private static (Compania Compania, CompaniaNegocio CompaniaNegocio, JerarquiaZona Zona, Lugar LugarRaiz, Lugar LugarHijo) CrearDatosPrueba(UsuarioContextoDb contexto)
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

        var zona = new JerarquiaZona(
            companiaNegocio.IdTenant,
            null,
            "REGION",
            "Region Norte",
            "/raiz/1",
            0,
            "test");
        zona.EstablecerIdAffinity(1, "test");

        var lugarRaiz = new Lugar(
            compania.IdCompania,
            zona.IdZona,
            null,
            "LUG-001",
            "Lugar Raíz",
            "test");
        lugarRaiz.EstablecerIdAffinity(10, "test");

        var lugarHijo = new Lugar(
            compania.IdCompania,
            zona.IdZona,
            lugarRaiz.IdLugar,
            "LUG-002",
            "Lugar Hijo",
            "test");
        lugarHijo.EstablecerIdAffinity(11, "test");

        contexto.Companias.Add(compania);
        contexto.CompaniaNegocios.Add(companiaNegocio);
        contexto.JerarquiaZonas.Add(zona);
        contexto.Lugares.Add(lugarRaiz);
        contexto.Lugares.Add(lugarHijo);
        contexto.SaveChanges();

        return (compania, companiaNegocio, zona, lugarRaiz, lugarHijo);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoLugarExiste_DeberiaRetornarLugar()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, _, lugarRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(lugarRaiz.IdLugar);

        Assert.NotNull(resultado);
        Assert.Equal(lugarRaiz.IdLugar, resultado.IdLugar);
        Assert.Equal(lugarRaiz.NombreLugar, resultado.NombreLugar);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoLugarNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(Guid.NewGuid());

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivoAsync_CuandoLugarExisteYEstaActivo_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, _, lugarRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivoAsync(lugarRaiz.IdLugar);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivoAsync_CuandoLugarNoExiste_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivoAsync(Guid.NewGuid());

        Assert.False(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivoAsync_CuandoLugarEstaInactivo_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, _, lugarRaiz, _) = CrearDatosPrueba(contexto);
        lugarRaiz.Desactivar("test");
        contexto.SaveChanges();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivoAsync(lugarRaiz.IdLugar);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ExistenYEstanActivosAsync_CuandoTodosExisten_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, _, lugarRaiz, lugarHijo) = CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);
        var ids = new List<Guid> { lugarRaiz.IdLugar, lugarHijo.IdLugar };

        var resultado = await repositorio.ExistenYEstanActivosAsync(ids);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExistenYEstanActivosAsync_CuandoListaVacia_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ExistenYEstanActivosAsync(new List<Guid>());

        Assert.True(resultado);
    }

    [Fact]
    public async Task ObtenerPorCompaniaAsync_DeberiaRetornarLugaresOrdenadosPorNombre()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (compania, _, _, _, _) = CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCompaniaAsync(compania.IdCompania);

        Assert.Equal(2, resultado.Count);
        Assert.True(resultado[0].NombreLugar.CompareTo(resultado[1].NombreLugar) <= 0);
    }

    [Fact]
    public async Task ObtenerHijosAsync_DeberiaRetornarSoloLugaresHijos()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, _, lugarRaiz, lugarHijo) = CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerHijosAsync(lugarRaiz.IdLugar);

        Assert.Single(resultado);
        Assert.Equal(lugarHijo.IdLugar, resultado[0].IdLugar);
    }

    [Fact]
    public async Task ObtenerRaicesPorCompaniaAsync_DeberiaRetornarSoloLugaresSinPadre()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (compania, _, _, lugarRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerRaicesPorCompaniaAsync(compania.IdCompania);

        Assert.Single(resultado);
        Assert.Equal(lugarRaiz.IdLugar, resultado[0].IdLugar);
    }

    [Fact]
    public async Task ObtenerPorZonaAsync_DeberiaRetornarLugaresDeLaZona()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, zona, _, _) = CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorZonaAsync(zona.IdZona);

        Assert.Equal(2, resultado.Count);
    }

    [Fact]
    public async Task ObtenerPorIdAffinityAsync_CuandoLugarExiste_DeberiaRetornarLugar()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, _, _, lugarRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAffinityAsync(10);

        Assert.NotNull(resultado);
        Assert.Equal(lugarRaiz.IdLugar, resultado.IdLugar);
        Assert.Equal(10, resultado.IdAffinity);
    }

    [Fact]
    public async Task ObtenerPorIdAffinityAsync_CuandoLugarNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        CrearDatosPrueba(contexto);
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAffinityAsync(999);

        Assert.Null(resultado);
    }
}
