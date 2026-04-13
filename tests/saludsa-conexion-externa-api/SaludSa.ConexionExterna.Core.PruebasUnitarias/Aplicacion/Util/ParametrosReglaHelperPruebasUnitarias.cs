using System.Text.Json;
using SaludSa.ConexionExterna.Core.Aplicacion.Util;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias.Aplicacion.Util;

/// <summary>
/// Pruebas unitarias para <see cref="ParametrosReglaHelper"/>.
/// </summary>
public class ParametrosReglaHelperPruebasUnitarias
{
    [Fact]
    public void ObtenerDecimal_ParametrosNull_DevuelveCero()
    {
        Assert.Equal(0, ParametrosReglaHelper.ObtenerDecimal(null, "cualquiera"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ObtenerDecimal_ClaveVacia_DevuelveCero(string? clave)
    {
        var dict = new Dictionary<string, object?> { { "a", 1m } };

        Assert.Equal(0, ParametrosReglaHelper.ObtenerDecimal(dict, clave!));
    }

    [Fact]
    public void ObtenerDecimal_ClaveInexistente_DevuelveCero()
    {
        var dict = new Dictionary<string, object?> { { "otra", 5m } };

        Assert.Equal(0, ParametrosReglaHelper.ObtenerDecimal(dict, "incentivo"));
    }

    [Fact]
    public void ObtenerDecimal_ComparacionInsensibleAMayusculas_EncuentraValor()
    {
        var dict = new Dictionary<string, object?> { { "InCentIvO", 12.5m } };

        Assert.Equal(12.5m, ParametrosReglaHelper.ObtenerDecimal(dict, "incentivo"));
    }

    [Theory]
    [InlineData(42)]
    [InlineData(42L)]
    [InlineData(42.5d)]
    [InlineData(42.5f)]
    public void ObtenerDecimal_TiposNumericos_ConvierteADecimal(object valor)
    {
        var dict = new Dictionary<string, object?> { { "n", valor } };

        var resultado = ParametrosReglaHelper.ObtenerDecimal(dict, "n");

        Assert.Equal(Convert.ToDecimal(valor, System.Globalization.CultureInfo.InvariantCulture), resultado);
    }

    [Fact]
    public void ObtenerDecimal_StringInvariante_ParseaCorrectamente()
    {
        var dict = new Dictionary<string, object?> { { "x", "99.75" } };

        Assert.Equal(99.75m, ParametrosReglaHelper.ObtenerDecimal(dict, "x"));
    }

    [Fact]
    public void ObtenerDecimal_StringNoNumerico_DevuelveCero()
    {
        var dict = new Dictionary<string, object?> { { "x", "no-numero" } };

        Assert.Equal(0, ParametrosReglaHelper.ObtenerDecimal(dict, "x"));
    }

    [Fact]
    public void ObtenerDecimal_ValorNull_DevuelveCero()
    {
        var dict = new Dictionary<string, object?> { { "x", null } };

        Assert.Equal(0, ParametrosReglaHelper.ObtenerDecimal(dict, "x"));
    }

    [Fact]
    public void ObtenerDecimal_JsonElementNumber_DevuelveDecimal()
    {
        using var doc = JsonDocument.Parse("""{"v": 3.14}""");
        var dict = new Dictionary<string, object?> { { "v", doc.RootElement.GetProperty("v") } };

        Assert.Equal(3.14m, ParametrosReglaHelper.ObtenerDecimal(dict, "v"));
    }

    [Fact]
    public void ObtenerDecimal_JsonElementStringNumerico_ParseaInvariante()
    {
        using var doc = JsonDocument.Parse("""{"v": "10.25"}""");
        var dict = new Dictionary<string, object?> { { "v", doc.RootElement.GetProperty("v") } };

        Assert.Equal(10.25m, ParametrosReglaHelper.ObtenerDecimal(dict, "v"));
    }

    [Fact]
    public void ObtenerDecimal_JsonElementStringInvalido_DevuelveCero()
    {
        using var doc = JsonDocument.Parse("""{"v": "abc"}""");
        var dict = new Dictionary<string, object?> { { "v", doc.RootElement.GetProperty("v") } };

        Assert.Equal(0, ParametrosReglaHelper.ObtenerDecimal(dict, "v"));
    }
}
