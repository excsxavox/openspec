using System.Text.Json;
using SaludSa.Compartido.Utilities;
using Xunit;

namespace SaludSa.Compartido.Tests.Utilities;

/// <summary>
/// Pruebas unitarias para <see cref="FormatoTexto"/>.
/// </summary>
public class FormatoTextoTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ConvertirACamelCase_TextoNuloOVacio_DevuelveVacio(string? texto)
    {
        var resultado = FormatoTexto.ConvertirACamelCase(texto);
        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ConvertirACamelCase_Region03Austro_DevuelveRegion03Austro()
    {
        var resultado = FormatoTexto.ConvertirACamelCase("REGIÓN 03 AUSTRO");
        Assert.Equal("region03Austro", resultado);
    }

    [Fact]
    public void ConvertirACamelCase_UnaSolaPalabra_DevuelveMinusculas()
    {
        var resultado = FormatoTexto.ConvertirACamelCase("TITULAR");
        Assert.Equal("titular", resultado);
    }

    [Fact]
    public void ConvertirACamelCase_ConTildesYCaracteresEspeciales_RemueveTildesYEspeciales()
    {
        // "ÁREA 5" sin º: quita tilde y deja área + 5 → area5
        var resultado = FormatoTexto.ConvertirACamelCase("ÁREA 5");
        Assert.Equal("area5", resultado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ConvertirAFormatoEncabezado_NombreNuloOVacio_DevuelveVacio(string? nombre)
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado(nombre);
        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ConvertirAFormatoEncabezado_NumeroCertificado_DevuelveNumerosConTilde()
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado("NumeroCertificado");
        Assert.Equal("NÚMERO CERTIFICADO", resultado);
    }

    [Fact]
    public void ConvertirAFormatoEncabezado_IdentificacionTitular_DevuelveIdentificacionConTilde()
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado("IdentificacionTitular");
        Assert.Equal("IDENTIFICACIÓN TITULAR", resultado);
    }

    [Fact]
    public void ConvertirAFormatoEncabezado_FechaPrimerPago_DevuelveFECHAPRIMERPAGO()
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado("FechaPrimerPago");
        Assert.Equal("FECHA PRIMER PAGO", resultado);
    }

    [Theory]
    [InlineData("NumeroPoliza", "NÚMERO PÓLIZA")]
    [InlineData("FechaAnioMes", "FECHA AÑO MES")]
    [InlineData("RegionZona", "REGIÓN ZONA")]
    [InlineData("NumDiasHabiles", "NUM DÍAS HABILES")]
    [InlineData("TelefonoContacto", "TELÉFONO CONTACTO")]
    [InlineData("MotivoCancelacion", "MOTIVO CANCELACIÓN")]
    public void ConvertirAFormatoEncabezado_VariasPropiedades_AplicaTildesEnPalabrasConocidas(string pascalCase, string esperado)
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado(pascalCase);
        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void ConvertirAFormatoEncabezado_RegiónNorte_ConservaTildeEnMayusculas()
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado("RegiónNorte");
        Assert.Equal("REGIÓN NORTE", resultado);
    }

    [Fact]
    public void AgregarCampoDerivadoCamelCase_ObjetoConCampoOrigen_AgregaCampoDestinoEnCamelCase()
    {
        var json = "{\"hierarchy_label\":\"REGIÓN\",\"name\":\"Test\"}";
        var elemento = JsonSerializer.Deserialize<JsonElement>(json);

        var resultado = FormatoTexto.AgregarCampoDerivadoCamelCase(elemento, "hierarchy_label", "hierarchy_code");

        Assert.Equal(JsonValueKind.Object, resultado.ValueKind);
        Assert.True(resultado.TryGetProperty("hierarchy_label", out var orig));
        Assert.Equal("REGIÓN", orig.GetString());
        Assert.True(resultado.TryGetProperty("hierarchy_code", out var dest));
        Assert.Equal("region", dest.GetString());
        Assert.True(resultado.TryGetProperty("name", out _));
    }

    [Fact]
    public void AgregarCampoDerivadoCamelCase_Array_ProcesaCadaElemento()
    {
        var json = "[{\"hierarchy_label\":\"A\"},{\"hierarchy_label\":\"B\"}]";
        var elemento = JsonSerializer.Deserialize<JsonElement>(json);

        var resultado = FormatoTexto.AgregarCampoDerivadoCamelCase(elemento, "hierarchy_label", "hierarchy_code");

        Assert.Equal(JsonValueKind.Array, resultado.ValueKind);
        Assert.Equal(2, resultado.GetArrayLength());
        Assert.Equal("a", resultado[0].GetProperty("hierarchy_code").GetString());
        Assert.Equal("b", resultado[1].GetProperty("hierarchy_code").GetString());
    }

    [Fact]
    public void AgregarCampoDerivadoCamelCase_ElementoNoObjetoNiArray_DevuelveMismoElemento()
    {
        var json = "\"solo texto\"";
        var elemento = JsonSerializer.Deserialize<JsonElement>(json);

        var resultado = FormatoTexto.AgregarCampoDerivadoCamelCase(elemento, "x", "y");

        Assert.Equal(JsonValueKind.String, resultado.ValueKind);
        Assert.Equal("solo texto", resultado.GetString());
    }
}
