using System.Text.Json;
using SaludSa.Catalogos.Infraestructura.Adaptadores;

namespace SaludSa.Catalogos.Infraestructura.PruebasUnitarias.Adaptadores;

public class ConvertidorJsonFlotanteAEnteroPruebasUnitarias
{
    private static JsonSerializerOptions OpcionesConConvertidor()
    {
        var opciones = new JsonSerializerOptions();
        opciones.Converters.Add(new ConvertidorJsonFlotanteAEntero());
        return opciones;
    }

    [Fact]
    public void Serializar_EnCamposIdEnterosComoFlotante_DeberiaEscribirEntero()
    {
        using var documento = JsonDocument.Parse("""{"id":9.0,"plan_id":12.0,"precio":19.99}""");
        var opciones = OpcionesConConvertidor();

        var json = JsonSerializer.Serialize(documento.RootElement, opciones);

        using var roundTrip = JsonDocument.Parse(json);
        Assert.Equal(9, roundTrip.RootElement.GetProperty("id").GetInt64());
        Assert.Equal(12, roundTrip.RootElement.GetProperty("plan_id").GetInt64());
        Assert.Equal(19.99, roundTrip.RootElement.GetProperty("precio").GetDouble());
    }

    [Fact]
    public void Serializar_EnCampoNoId_DeberiaConservarDecimal()
    {
        using var documento = JsonDocument.Parse("""{"monto":5.0}""");
        var opciones = OpcionesConConvertidor();

        var json = JsonSerializer.Serialize(documento.RootElement, opciones);

        using var roundTrip = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.Number, roundTrip.RootElement.GetProperty("monto").ValueKind);
        Assert.Equal(5.0, roundTrip.RootElement.GetProperty("monto").GetDouble());
    }

    [Fact]
    public void Serializar_EnArreglo_DeberiaConservarFlotanteSinNombrePropiedad()
    {
        using var documento = JsonDocument.Parse("""{"items":[7.0]}""");
        var opciones = OpcionesConConvertidor();

        var json = JsonSerializer.Serialize(documento.RootElement, opciones);

        using var roundTrip = JsonDocument.Parse(json);
        var primero = roundTrip.RootElement.GetProperty("items")[0];
        Assert.Equal(7.0, primero.GetDouble());
    }

    [Fact]
    public void Deserializar_Raiz_DeberiaClonarElemento()
    {
        var opciones = OpcionesConConvertidor();
        var elemento = JsonSerializer.Deserialize<JsonElement>("""{"x":1}""", opciones);

        Assert.Equal(1, elemento.GetProperty("x").GetInt32());
    }
}
