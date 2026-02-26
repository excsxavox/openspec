using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using SaludSa.Usuarios.Infraestructura.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="LugarRepositorio"/>.
/// Utiliza base de datos en memoria.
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

    private static JerarquiaZona CrearZona(Guid idCompania, string nombreZona = "Zona")
    {
        return new JerarquiaZona(
            idCompania,
            null,
            "ZONA",
            nombreZona,
            "/ruta",
            0,
            "test");
    }

    private static Lugar CrearLugar(
        Guid idCompania,
        Guid idZona,
        Guid? idLugarPadre = null,
        string codigo = "L001",
        string nombre = "Lugar Test")
    {
        return new Lugar(idCompania, idZona, idLugarPadre, codigo, nombre, "test");
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoLugarExiste_DeberiaRetornarLugar()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var lugar = CrearLugar(idCompania, zona.IdZona, null, "L001", "Sucursal Norte");
        contexto.Lugares.Add(lugar);
        await contexto.SaveChangesAsync();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(lugar.IdLugar, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(lugar.IdLugar, resultado.IdLugar);
        Assert.Equal("Sucursal Norte", resultado.NombreLugar);
        Assert.Equal("L001", resultado.CodigoLugar);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoLugarNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivoAsync_CuandoExisteYActivo_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var lugar = CrearLugar(idCompania, zona.IdZona);
        contexto.Lugares.Add(lugar);
        await contexto.SaveChangesAsync();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivoAsync(lugar.IdLugar, CancellationToken.None);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivoAsync_CuandoExisteYInactivo_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var lugar = CrearLugar(idCompania, zona.IdZona);
        lugar.Desactivar("test");
        contexto.Lugares.Add(lugar);
        await contexto.SaveChangesAsync();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivoAsync(lugar.IdLugar, CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ExisteYEstaActivoAsync_CuandoNoExiste_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ExisteYEstaActivoAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ExistenYEstanActivosAsync_ConListaVacia_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ExistenYEstanActivosAsync(new List<Guid>(), CancellationToken.None);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExistenYEstanActivosAsync_ConListaNull_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ExistenYEstanActivosAsync(null!, CancellationToken.None);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExistenYEstanActivosAsync_CuandoTodosExistenYActivos_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var l1 = CrearLugar(idCompania, zona.IdZona, null, "L1", "Lugar 1");
        var l2 = CrearLugar(idCompania, zona.IdZona, null, "L2", "Lugar 2");
        contexto.Lugares.AddRange(l1, l2);
        await contexto.SaveChangesAsync();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ExistenYEstanActivosAsync(
            new List<Guid> { l1.IdLugar, l2.IdLugar },
            CancellationToken.None);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExistenYEstanActivosAsync_CuandoUnoNoExiste_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var l1 = CrearLugar(idCompania, zona.IdZona);
        contexto.Lugares.Add(l1);
        await contexto.SaveChangesAsync();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ExistenYEstanActivosAsync(
            new List<Guid> { l1.IdLugar, Guid.NewGuid() },
            CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ObtenerPorCompaniaAsync_DeberiaRetornarSoloActivosDeEsaCompania()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var l1 = CrearLugar(idCompania, zona.IdZona, null, "L1", "A");
        var l2 = CrearLugar(idCompania, zona.IdZona, null, "L2", "B");
        l2.Desactivar("test");
        contexto.Lugares.AddRange(l1, l2);
        await contexto.SaveChangesAsync();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCompaniaAsync(idCompania, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("A", resultado[0].NombreLugar);
    }

    [Fact]
    public async Task ObtenerHijosAsync_DeberiaRetornarLugaresHijosActivos()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var raiz = CrearLugar(idCompania, zona.IdZona, null, "R", "Raíz");
        contexto.Lugares.Add(raiz);
        await contexto.SaveChangesAsync();
        var hijo = CrearLugar(idCompania, zona.IdZona, raiz.IdLugar, "H", "Hijo");
        contexto.Lugares.Add(hijo);
        await contexto.SaveChangesAsync();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerHijosAsync(raiz.IdLugar, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("Hijo", resultado[0].NombreLugar);
        Assert.Equal(raiz.IdLugar, resultado[0].IdLugarPadre);
    }

    [Fact]
    public async Task ObtenerRaicesPorCompaniaAsync_DeberiaRetornarSoloRaicesActivas()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var raiz = CrearLugar(idCompania, zona.IdZona, null, "R", "Raíz");
        var hijo = CrearLugar(idCompania, zona.IdZona, raiz.IdLugar, "H", "Hijo");
        contexto.Lugares.AddRange(raiz, hijo);
        await contexto.SaveChangesAsync();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerRaicesPorCompaniaAsync(idCompania, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("Raíz", resultado[0].NombreLugar);
        Assert.Null(resultado[0].IdLugarPadre);
    }

    [Fact]
    public async Task ObtenerPorZonaAsync_DeberiaRetornarLugaresActivosDeEsaZona()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var l1 = CrearLugar(idCompania, zona.IdZona, null, "L1", "Lugar Zona");
        contexto.Lugares.Add(l1);
        await contexto.SaveChangesAsync();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorZonaAsync(zona.IdZona, CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("Lugar Zona", resultado[0].NombreLugar);
        Assert.Equal(zona.IdZona, resultado[0].IdZona);
    }

    [Fact]
    public async Task ObtenerPorIdAffinityAsync_CuandoExiste_DeberiaRetornarLugar()
    {
        await using var contexto = CrearContextoEnMemoria();
        var idCompania = Guid.NewGuid();
        var zona = CrearZona(idCompania);
        contexto.JerarquiaZonas.Add(zona);
        await contexto.SaveChangesAsync();
        var lugar = CrearLugar(idCompania, zona.IdZona);
        lugar.EstablecerIdAffinity(200, "test");
        contexto.Lugares.Add(lugar);
        await contexto.SaveChangesAsync();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAffinityAsync(200, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(lugar.IdLugar, resultado.IdLugar);
        Assert.Equal(200, resultado.IdAffinity);
    }

    [Fact]
    public async Task ObtenerPorIdAffinityAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        var repositorio = new LugarRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAffinityAsync(999, CancellationToken.None);

        Assert.Null(resultado);
    }
}
