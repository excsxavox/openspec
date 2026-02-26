using System.Text.Json;
using SaludSa.Ventas.Api.PuntosFinales.Digitalizacion.v1;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Digitalizacion.v1;

/// <summary>
/// Pruebas unitarias para <see cref="FiltrosZonificacionDigitalizacionHelper"/>.
/// </summary>
public class FiltrosZonificacionDigitalizacionHelperPruebasUnitarias
{
    [Fact]
    public void ExtraerIdJerarquiaZona_ConZonaValida_DeberiaRetornarGuid()
    {
        var zonaGuid = Guid.NewGuid();
        var request = new ConsultarDigitalizacionRequest
        {
            FiltrosDinamicos = new Dictionary<string, JsonElement>
            {
                { "zona", JsonSerializer.SerializeToElement(zonaGuid.ToString()) }
            }
        };

        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerIdJerarquiaZona(request);

        Assert.Equal(zonaGuid, resultado);
    }

    [Fact]
    public void ExtraerIdJerarquiaZona_ConRegionValidaYSinZona_DeberiaRetornarGuidRegion()
    {
        var regionGuid = Guid.NewGuid();
        var request = new ConsultarDigitalizacionRequest
        {
            FiltrosDinamicos = new Dictionary<string, JsonElement>
            {
                { "region", JsonSerializer.SerializeToElement(regionGuid.ToString()) }
            }
        };

        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerIdJerarquiaZona(request);

        Assert.Equal(regionGuid, resultado);
    }

    [Fact]
    public void ExtraerIdJerarquiaZona_ConRequestVacio_DeberiaRetornarNull()
    {
        var request = new ConsultarDigitalizacionRequest();

        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerIdJerarquiaZona(request);

        Assert.Null(resultado);
    }

    [Fact]
    public void ExtraerIdLugar_ConLugarValido_DeberiaRetornarGuid()
    {
        var lugarGuid = Guid.NewGuid();
        var request = new ConsultarDigitalizacionRequest(Lugar: lugarGuid.ToString());

        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerIdLugar(request);

        Assert.Equal(lugarGuid, resultado);
    }

    [Fact]
    public void ExtraerIdLugar_ConRequestVacio_DeberiaRetornarNull()
    {
        var request = new ConsultarDigitalizacionRequest();

        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerIdLugar(request);
        Assert.Null(resultado);
    }

    [Fact]
    public void ExtraerValoresGruposProducto_ConGruposProductoNoVacios_DeberiaRetornarLista()
    {
        var request = new ConsultarDigitalizacionRequest(GruposProducto: new[] { "G1", "G2" });

        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerValoresGruposProducto(request);

        var lista = resultado.ToList();
        Assert.Equal(2, lista.Count);
        Assert.Contains("G1", lista.Cast<string>());
        Assert.Contains("G2", lista.Cast<string>());
    }

    [Fact]
    public void ExtraerValoresProductos_ConProductosNoVacios_DeberiaRetornarLista()
    {
        var request = new ConsultarDigitalizacionRequest(Productos: new[] { "P1" });

        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerValoresProductos(request);

        var lista = resultado.ToList();
        Assert.Equal(1, lista.Count);
        Assert.Equal("P1", lista[0]);
    }

    [Fact]
    public void ExtraerValoresPlanes_ConPlanesNoVacios_DeberiaRetornarLista()
    {
        var request = new ConsultarDigitalizacionRequest(Planes: new[] { "Plan1" });

        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerValoresPlanes(request);

        var lista = resultado.ToList();
        Assert.Equal(1, lista.Count);
        Assert.Equal("Plan1", lista[0]);
    }

    [Fact]
    public void ExtraerEstadosDesdeFiltrosDinamicos_ConFiltrosNull_DeberiaRetornarListaVacia()
    {
        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerEstadosDesdeFiltrosDinamicos(null);

        Assert.NotNull(resultado);
        Assert.Equal(0, resultado.Count);
    }

    [Fact]
    public void ExtraerEstadosDesdeFiltrosDinamicos_ConEstadosEnArray_DeberiaRetornarLista()
    {
        var estadosJson = JsonSerializer.SerializeToElement(new[] { "E1", "E2" });
        var filtros = new Dictionary<string, JsonElement> { { "estados", estadosJson } };

        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerEstadosDesdeFiltrosDinamicos(filtros);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        Assert.Contains("E1", resultado);
        Assert.Contains("E2", resultado);
    }

    [Fact]
    public void ExtraerIdJerarquiaZona_ConZonaEnFiltrosDinamicos_DeberiaRetornarGuid()
    {
        var zonaGuid = Guid.NewGuid();
        var request = new ConsultarDigitalizacionRequest
        {
            FiltrosDinamicos = new Dictionary<string, JsonElement>
            {
                { "zona", JsonSerializer.SerializeToElement(zonaGuid.ToString()) }
            }
        };

        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerIdJerarquiaZona(request);

        Assert.Equal(zonaGuid, resultado);
    }

    [Fact]
    public void ExtraerIdLugar_ConLugarEnFiltrosDinamicos_DeberiaRetornarGuid()
    {
        var lugarGuid = Guid.NewGuid();
        var request = new ConsultarDigitalizacionRequest
        {
            FiltrosDinamicos = new Dictionary<string, JsonElement>
            {
                { "agencia", JsonSerializer.SerializeToElement(lugarGuid.ToString()) }
            }
        };

        var resultado = FiltrosZonificacionDigitalizacionHelper.ExtraerIdLugar(request);

        Assert.Equal(lugarGuid, resultado);
    }
}
