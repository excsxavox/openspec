using System.Reflection;
using Microsoft.EntityFrameworkCore;
using SaludSa.Menu.Core.Dominio.ConfiguracionVenta;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Infraestructura.Persistencia;
using SaludSa.Menu.Infraestructura.Repositorios;

namespace SaludSa.Menu.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="ParametrizacionVentanaRepositorio"/>.
/// </summary>
public class ParametrizacionVentanaRepositorioPruebasUnitarias
{
    private static MenuContextoDb CrearContexto()
    {
        var options = new DbContextOptionsBuilder<MenuContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new MenuContextoDb(options);
    }

    private static void EstablecerIdCompania(ParametrizacionVentana entidad, Guid idCompania)
    {
        var tipo = typeof(ParametrizacionVentana).BaseType!;
        var prop = tipo.GetProperty("IdCompania", BindingFlags.Public | BindingFlags.Instance);
        prop!.SetValue(entidad, idCompania);
    }

    [Fact]
    public void Constructor_ConContextoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ParametrizacionVentanaRepositorio(null!));

        Assert.Equal("contexto", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerPorComponenteCompaniaCodigoAsync_CuandoExisteParametrizacionActiva_DeberiaRetornarla()
    {
        var componente = FabricaComponenteUI.Crear(new DatosComponenteUI(
            "nueva-venta",
            "Nueva Venta",
            "/nueva-venta",
            "icon",
            1,
            true,
            null,
            "test"));
        var idComponente = componente.IdComponenteUI;
        var idCompania = Guid.NewGuid();
        const string codigo = "consultar-cliente-config";
        const string urlJson = "https://storage.blob.core.windows.net/container/config.json";

        await using var contexto = CrearContexto();
        contexto.ComponentesUI.Add(componente);
        await contexto.SaveChangesAsync();

        var parametrizacion = new ParametrizacionVentana
        {
            IdParametrizacionVentana = Guid.NewGuid(),
            IdComponenteUI = idComponente,
            CodigoConfiguracion = codigo,
            UrlJson = urlJson,
            Tipo = TipoParametrizacionVentana.Generic
        };
        parametrizacion.MarcarCreacion("test");
        EstablecerIdCompania(parametrizacion, idCompania);
        contexto.ParametrizacionesVentana.Add(parametrizacion);
        await contexto.SaveChangesAsync();

        var sut = new ParametrizacionVentanaRepositorio(contexto);

        var resultado = await sut.ObtenerPorComponenteCompaniaCodigoAsync(
            idComponente,
            idCompania,
            codigo);

        Assert.NotNull(resultado);
        Assert.Equal(urlJson, resultado.UrlJson);
        Assert.Equal(codigo, resultado.CodigoConfiguracion);
    }

    [Fact]
    public async Task ObtenerPorComponenteCompaniaCodigoAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContexto();
        var sut = new ParametrizacionVentanaRepositorio(contexto);

        var resultado = await sut.ObtenerPorComponenteCompaniaCodigoAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "inexistente");

        Assert.Null(resultado);
    }
}
