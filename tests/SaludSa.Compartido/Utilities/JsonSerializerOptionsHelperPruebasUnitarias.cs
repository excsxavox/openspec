using System.Text.Json;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Compartido.PruebasUnitarias.Utilities;

/// <summary>
/// Pruebas unitarias para <see cref="JsonSerializerOptionsHelper"/>.
/// </summary>
public class JsonSerializerOptionsHelperPruebasUnitarias
{
    [Fact]
    public void CaseInsensitive_NoDeberiaSerNull()
    {
        Assert.NotNull(JsonSerializerOptionsHelper.CaseInsensitive);
    }

    [Fact]
    public void CaseInsensitive_DeberiaDeserializarConPropiedadEnMayusculas()
    {
        var json = "{\"NOMBRE\":\"Test\",\"VALOR\":42}";
        var options = JsonSerializerOptionsHelper.CaseInsensitive;

        var obj = JsonSerializer.Deserialize<DtoCaseInsensitive>(json, options);

        Assert.NotNull(obj);
        Assert.Equal("Test", obj.Nombre);
        Assert.Equal(42, obj.Valor);
    }

    [Fact]
    public void CaseInsensitive_SerializarYDeserializarRoundTrip_DeberiaPreservarDatos()
    {
        var obj = new { Nombre = "X", Valor = 10 };
        var options = JsonSerializerOptionsHelper.CaseInsensitive;
        var json = JsonSerializer.Serialize(obj, options);
        var deserializado = JsonSerializer.Deserialize<JsonElement>(json, options);

        Assert.Equal("X", deserializado.GetProperty("Nombre").GetString());
        Assert.Equal(10, deserializado.GetProperty("Valor").GetInt32());
    }

    private sealed class DtoCaseInsensitive
    {
        public string Nombre { get; set; } = string.Empty;
        public int Valor { get; set; }
    }
}
