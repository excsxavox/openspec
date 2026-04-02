using System.Text.Json;
using System.Text.Json.Serialization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Pruebas unitarias para <see cref="CadenaOListaCadenasJsonConverter"/>.
/// </summary>
public class CadenaOListaCadenasJsonConverterPruebasUnitarias
{
    private sealed class PayloadConFiltro
    {
        [JsonConverter(typeof(CadenaOListaCadenasJsonConverter))]
        public List<string>? Filtro { get; set; }
    }

    private static JsonSerializerOptions OpcionesConNullExplicito() => new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    [Fact]
    public void Deserialize_CuandoPropiedadEsNull_DeberiaRetornarNull()
    {
        var json = """{"Filtro":null}""";
        var dto = JsonSerializer.Deserialize<PayloadConFiltro>(json);
        Assert.Null(dto!.Filtro);
    }

    [Fact]
    public void Deserialize_CuandoEsCadena_DeberiaRetornarListaConUnElementoRecortado()
    {
        var json = """{"Filtro":"  Centro  "}""";
        var dto = JsonSerializer.Deserialize<PayloadConFiltro>(json);
        Assert.NotNull(dto!.Filtro);
        Assert.Single(dto.Filtro);
        Assert.Equal("Centro", dto.Filtro[0]);
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    public void Deserialize_CuandoCadenaVaciaOBlanca_DeberiaRetornarListaVacia(string fragmentoCadena)
    {
        var json = $$"""{"Filtro":{{fragmentoCadena}}}""";
        var dto = JsonSerializer.Deserialize<PayloadConFiltro>(json);
        Assert.NotNull(dto!.Filtro);
        Assert.Empty(dto.Filtro);
    }

    [Fact]
    public void Deserialize_CuandoEsArregloDeCadenas_DeberiaRetornarListaSinVacios()
    {
        var json = """{"Filtro":["  a  ","","  ","b"]}""";
        var dto = JsonSerializer.Deserialize<PayloadConFiltro>(json);
        Assert.NotNull(dto!.Filtro);
        Assert.Equal(new[] { "a", "b" }, dto.Filtro);
    }

    [Fact]
    public void Deserialize_CuandoArregloContieneNumeros_DeberiaAgregarRepresentacionInvariante()
    {
        var json = """{"Filtro":[10,20]}""";
        var dto = JsonSerializer.Deserialize<PayloadConFiltro>(json);
        Assert.NotNull(dto!.Filtro);
        Assert.Equal(new[] { "10", "20" }, dto.Filtro);
    }

    [Fact]
    public void Deserialize_CuandoArregloContieneObjeto_DeberiaOmitirConSkip()
    {
        var json = """{"Filtro":["x",{"k":1}]}""";
        var dto = JsonSerializer.Deserialize<PayloadConFiltro>(json);
        Assert.NotNull(dto!.Filtro);
        Assert.Single(dto.Filtro);
        Assert.Equal("x", dto.Filtro[0]);
    }

    [Fact]
    public void Deserialize_CuandoPropiedadEsNumero_DeberiaRetornarListaConUnElemento()
    {
        var json = """{"Filtro":144}""";
        var dto = JsonSerializer.Deserialize<PayloadConFiltro>(json);
        Assert.NotNull(dto!.Filtro);
        Assert.Single(dto.Filtro);
        Assert.Equal("144", dto.Filtro[0]);
    }

    [Fact]
    public void Deserialize_CuandoTokenNoSoportado_DeberiaLanzarJsonException()
    {
        var json = """{"Filtro":true}""";
        var ex = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<PayloadConFiltro>(json));
        Assert.Contains("No se puede convertir token", ex.Message);
    }

    [Fact]
    public void Deserialize_RaizNumero_ConConverterEnOpciones_DeberiaRetornarLista()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new CadenaOListaCadenasJsonConverter());
        var lista = JsonSerializer.Deserialize<List<string>>("42", options);
        Assert.NotNull(lista);
        Assert.Single(lista);
        Assert.Equal("42", lista[0]);
    }

    [Fact]
    public void Deserialize_RaizNull_ConConverterEnOpciones_DeberiaRetornarNull()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new CadenaOListaCadenasJsonConverter());
        var lista = JsonSerializer.Deserialize<List<string>>("null", options);
        Assert.Null(lista);
    }

    [Fact]
    public void Deserialize_RaizBoolean_ConConverterEnOpciones_DeberiaLanzarJsonException()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new CadenaOListaCadenasJsonConverter());
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<List<string>>("true", options));
    }

    [Fact]
    public void Serialize_CuandoListaEsNull_DeberiaEscribirNull()
    {
        var payload = new PayloadConFiltro { Filtro = null };
        var json = JsonSerializer.Serialize(payload, OpcionesConNullExplicito());
        Assert.Contains("\"Filtro\":null", json);
    }

    [Fact]
    public void Serialize_CuandoListaVacia_DeberiaEscribirArregloVacio()
    {
        var payload = new PayloadConFiltro { Filtro = new List<string>() };
        var json = JsonSerializer.Serialize(payload, OpcionesConNullExplicito());
        Assert.Contains("\"Filtro\":[]", json);
    }

    [Fact]
    public void Serialize_CuandoListaTieneElementos_DeberiaEscribirArregloDeCadenas()
    {
        var payload = new PayloadConFiltro { Filtro = new List<string> { "uno", "dos" } };
        var json = JsonSerializer.Serialize(payload, OpcionesConNullExplicito());
        Assert.Contains("\"Filtro\":[\"uno\",\"dos\"]", json);
    }

    [Fact]
    public void RoundTrip_CadenaYArreglo_DeberiaConservarSemanticaEsperada()
    {
        var original = new PayloadConFiltro { Filtro = new List<string> { "r1", "r2" } };
        var json = JsonSerializer.Serialize(original, OpcionesConNullExplicito());
        var roundTrip = JsonSerializer.Deserialize<PayloadConFiltro>(json);
        Assert.NotNull(roundTrip!.Filtro);
        Assert.Equal(original.Filtro, roundTrip.Filtro);
    }
}
