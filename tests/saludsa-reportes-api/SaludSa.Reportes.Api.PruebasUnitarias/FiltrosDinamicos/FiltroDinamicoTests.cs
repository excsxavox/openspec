using System.Text.Json;

namespace SaludSa.Reportes.Api.PruebasUnitarias.FiltrosDinamicos;

/// <summary>
/// Pruebas unitarias para filtros dinámicos (Dictionary&lt;string, JsonElement&gt;).
/// El proyecto usa FiltrosDinamicos en ReporteFiltrosBase, no un DTO con Valor/Operador/ValorTo.
/// </summary>
public class FiltroDinamicoTests
{
    [Fact]
    public void FiltrosDinamicos_ConRegion_DeberiaContenerClaveYValor()
    {
        // Arrange & Act
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", JsonSerializer.SerializeToElement("144") }
        };

        // Assert
        Assert.True(filtrosDinamicos.ContainsKey("region"));
        Assert.Equal("144", filtrosDinamicos["region"].GetString());
    }

    [Fact]
    public void FiltrosDinamicos_ConZona_DeberiaContenerClaveYValor()
    {
        // Arrange & Act
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "zona", JsonSerializer.SerializeToElement("193") }
        };

        // Assert
        Assert.True(filtrosDinamicos.ContainsKey("zona"));
        Assert.Equal("193", filtrosDinamicos["zona"].GetString());
    }

    [Fact]
    public void FiltrosDinamicos_ConAgencia_DeberiaContenerClaveYValor()
    {
        // Arrange & Act
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "agencia", JsonSerializer.SerializeToElement("657") }
        };

        // Assert
        Assert.True(filtrosDinamicos.ContainsKey("agencia"));
        Assert.Equal("657", filtrosDinamicos["agencia"].GetString());
    }

    [Fact]
    public void FiltrosDinamicos_ConArrayDeValores_DeberiaContenerMultiplesValores()
    {
        // Arrange & Act
        var valores = new[] { "141", "144" };
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", JsonSerializer.SerializeToElement(valores) }
        };

        // Assert
        Assert.True(filtrosDinamicos.ContainsKey("region"));
        var array = filtrosDinamicos["region"];
        Assert.Equal(JsonValueKind.Array, array.ValueKind);
        Assert.Equal(2, array.GetArrayLength());
        Assert.Equal("141", array[0].GetString());
        Assert.Equal("144", array[1].GetString());
    }
}
