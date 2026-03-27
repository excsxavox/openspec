using System.Text.Json;
using SaludSa.Compartido.Utilities;

namespace SaludSa.Compartido.PruebasUnitarias.Utilities;

/// <summary>
/// Pruebas unitarias para <see cref="FormatoTexto"/>.
/// </summary>
public class FormatoTextoPruebasUnitarias
{
    #region ConvertirACamelCase

    [Fact]
    public void ConvertirACamelCase_ConTextoNull_DeberiaRetornarVacio()
    {
        var resultado = FormatoTexto.ConvertirACamelCase(null);

        Assert.Empty(resultado);
    }

    [Fact]
    public void ConvertirACamelCase_ConTextoVacio_DeberiaRetornarVacio()
    {
        var resultado = FormatoTexto.ConvertirACamelCase("   ");

        Assert.Empty(resultado);
    }

    [Fact]
    public void ConvertirACamelCase_ConTextoSimple_DeberiaRetornarCamelCase()
    {
        var resultado = FormatoTexto.ConvertirACamelCase("REGIÓN 03 AUSTRO");

        Assert.Equal("region03Austro", resultado);
    }

    [Fact]
    public void ConvertirACamelCase_ConUnaPalabra_DeberiaRetornarMinusculas()
    {
        var resultado = FormatoTexto.ConvertirACamelCase("HOLA");

        Assert.Equal("hola", resultado);
    }

    [Fact]
    public void ConvertirACamelCase_ConAcentos_DeberiaRemoverTildes()
    {
        var resultado = FormatoTexto.ConvertirACamelCase("Área México");

        Assert.Equal("areaMexico", resultado);
    }

    [Fact]
    public void ConvertirACamelCase_ConCaracteresEspeciales_DeberiaRemoverlos()
    {
        var resultado = FormatoTexto.ConvertirACamelCase("Test @#$  Value");

        Assert.Equal("testValue", resultado);
    }

    #endregion

    #region ConvertirAFormatoEncabezado

    [Fact]
    public void ConvertirAFormatoEncabezado_ConTextoNull_DeberiaRetornarVacio()
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado(null);

        Assert.Empty(resultado);
    }

    [Fact]
    public void ConvertirAFormatoEncabezado_ConPascalCase_DeberiaRetornarMayusculasConEspacios()
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado("NumeroCertificado");

        Assert.Equal("NÚMERO CERTIFICADO", resultado);
    }

    [Fact]
    public void ConvertirAFormatoEncabezado_ConUnaPalabra_DeberiaRetornarMayusculas()
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado("Nombre");

        Assert.Equal("NOMBRE", resultado);
    }

    [Fact]
    public void ConvertirAFormatoEncabezado_ConTextoVacio_DeberiaRetornarVacio()
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado("");

        Assert.Empty(resultado);
    }

    [Theory]
    [InlineData("NumeroPoliza", "NÚMERO PÓLIZA")]
    [InlineData("FechaAnioMes", "FECHA AÑO MES")]
    [InlineData("RegionZona", "REGIÓN ZONA")]
    [InlineData("NumDiasHabiles", "NUM DÍAS HABILES")]
    [InlineData("TelefonoContacto", "TELÉFONO CONTACTO")]
    [InlineData("MotivoCancelacion", "MOTIVO CANCELACIÓN")]
    public void ConvertirAFormatoEncabezado_ConPalabrasDelDiccionario_DeberiaAplicarTildes(string pascalCase, string esperado)
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado(pascalCase);

        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void ConvertirAFormatoEncabezado_ConPalabrasYaAcentuadas_DeberiaConservarTildesTrasMayusculas()
    {
        var resultado = FormatoTexto.ConvertirAFormatoEncabezado("RegiónNorte");

        Assert.Equal("REGIÓN NORTE", resultado);
    }

    #endregion

    #region AgregarCampoDerivadoCamelCase

    [Fact]
    public void AgregarCampoDerivadoCamelCase_ConObjetoQueContieneCampoOrigen_DeberiaAgregarCampoDestinoEnCamelCase()
    {
        var json = "{\"hierarchy_label\":\"REGIÓN\",\"name\":\"Test\"}";
        using var doc = JsonDocument.Parse(json);
        var elemento = doc.RootElement.Clone();

        var resultado = FormatoTexto.AgregarCampoDerivadoCamelCase(elemento, "hierarchy_label", "hierarchy_code");

        var resultadoJson = resultado.GetRawText();
        Assert.Contains("\"hierarchy_code\"", resultadoJson);
        Assert.Contains("\"region\"", resultadoJson);
    }

    [Fact]
    public void AgregarCampoDerivadoCamelCase_ConArray_DeberiaProcesarCadaElemento()
    {
        var json = "[{\"hierarchy_label\":\"A\"},{\"hierarchy_label\":\"B C\"}]";
        using var doc = JsonDocument.Parse(json);
        var elemento = doc.RootElement.Clone();

        var resultado = FormatoTexto.AgregarCampoDerivadoCamelCase(elemento, "hierarchy_label", "code");

        Assert.Equal(JsonValueKind.Array, resultado.ValueKind);
        Assert.Equal(2, resultado.GetArrayLength());
    }

    [Fact]
    public void AgregarCampoDerivadoCamelCase_ConObjetoSinCampoOrigen_DeberiaDevolverObjetoSinCambios()
    {
        var json = "{\"otro\":\"valor\"}";
        using var doc = JsonDocument.Parse(json);
        var elemento = doc.RootElement.Clone();

        var resultado = FormatoTexto.AgregarCampoDerivadoCamelCase(elemento, "hierarchy_label", "hierarchy_code");

        Assert.Contains("\"otro\"", resultado.GetRawText());
    }

    #endregion
}
