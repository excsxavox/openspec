using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Infraestructura.Helpers;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Infraestructura.Helpers;

/// <summary>
/// Pruebas unitarias para DescripcionJsonHelper.
/// </summary>
public class DescripcionJsonHelperPruebasUnitarias
{
    private readonly Mock<ILogger> _mockLogger;

    public DescripcionJsonHelperPruebasUnitarias()
    {
        _mockLogger = new Mock<ILogger>();
        _mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
    }

    #region ParsearCamposDinamicos

    [Fact]
    public void ParsearCamposDinamicos_ConJsonValido_DeberiaRetornarDiccionarioConCampos()
    {
        // Arrange
        var descripcionJson = "{\"region\": \"REGION 01\", \"zona\": \"ZONA SUR\", \"agencia\": \"530 AG.ATAHUALPA\"}";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(3, resultado.Count);
        Assert.Equal("REGION 01", resultado["region"]);
        Assert.Equal("ZONA SUR", resultado["zona"]);
        Assert.Equal("530 AG.ATAHUALPA", resultado["agencia"]);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConJsonValidoCaseInsensitive_DeberiaRetornarCamposSinImportarMayusculas()
    {
        // Arrange
        var descripcionJson = "{\"Region\": \"REGION 01\", \"ZONA\": \"ZONA SUR\"}";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        Assert.Equal("REGION 01", resultado["region"]);
        Assert.Equal("REGION 01", resultado["Region"]);
        Assert.Equal("ZONA SUR", resultado["zona"]);
        Assert.Equal("ZONA SUR", resultado["ZONA"]);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConJsonConTiposMixtos_DeberiaConvertirTiposCorrectamente()
    {
        // Arrange
        var descripcionJson = "{\"texto\": \"valor\", \"numero\": 123, \"decimal\": 45.67, \"booleano\": true, \"falso\": false}";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(5, resultado.Count);
        Assert.Equal("valor", resultado["texto"]);
        Assert.Equal(123, resultado["numero"]);
        Assert.Equal(45.67, resultado["decimal"]);
        Assert.Equal(true, resultado["booleano"]);
        Assert.Equal(false, resultado["falso"]);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConJsonConValorNull_DeberiaOmitirValoresNull()
    {
        // Arrange
        var descripcionJson = "{\"campo1\": \"valor\", \"campo2\": null, \"campo3\": \"otro\"}";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        Assert.Equal("valor", resultado["campo1"]);
        Assert.Equal("otro", resultado["campo3"]);
        Assert.False(resultado.ContainsKey("campo2"));
    }

    [Fact]
    public void ParsearCamposDinamicos_ConJsonVacio_DeberiaRetornarNull()
    {
        // Arrange
        var descripcionJson = "{}";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConStringNull_DeberiaRetornarNull()
    {
        // Arrange
        string? descripcionJson = null;

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConStringVacio_DeberiaRetornarNull()
    {
        // Arrange
        var descripcionJson = "";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConStringSoloEspacios_DeberiaRetornarNull()
    {
        // Arrange
        var descripcionJson = "   ";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConJsonInvalidoNoEmpiezaConLlave_DeberiaRetornarNullYLoggearWarning()
    {
        // Arrange
        var descripcionJson = "texto plano no json";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson, _mockLogger.Object);

        // Assert
        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("DESCRIPCION_JSON no es un JSON válido")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConJsonMalformado_DeberiaRetornarNullYLoggearError()
    {
        // Arrange
        var descripcionJson = "{\"campo\": \"valor\""; // JSON incompleto

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson, _mockLogger.Object);

        // Assert
        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error al parsear DESCRIPCION_JSON")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConJsonConEspaciosAlrededor_DeberiaProcesarCorrectamente()
    {
        // Arrange
        var descripcionJson = "   {\"region\": \"REGION 01\"}   ";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.Count);
        Assert.Equal("REGION 01", resultado["region"]);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConNumeroGrande_DeberiaConvertirADouble()
    {
        // Arrange
        var descripcionJson = "{\"numeroGrande\": 2147483648}"; // Mayor que int.MaxValue

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.Count);
        Assert.IsType<double>(resultado["numeroGrande"]);
        Assert.Equal(2147483648.0, resultado["numeroGrande"]);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConNumeroEntero_DeberiaConvertirAInt()
    {
        // Arrange
        var descripcionJson = "{\"numero\": 42}";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.Count);
        Assert.IsType<int>(resultado["numero"]);
        Assert.Equal(42, resultado["numero"]);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConJsonConArray_DeberiaUsarRawText()
    {
        // Arrange
        var descripcionJson = "{\"array\": [1, 2, 3]}";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.Count);
        // El JSON se serializa con espacios, así que verificamos que contiene los valores
        Assert.Contains("1", resultado["array"]!.ToString()!);
        Assert.Contains("2", resultado["array"]!.ToString()!);
        Assert.Contains("3", resultado["array"]!.ToString()!);
    }

    [Fact]
    public void ParsearCamposDinamicos_ConJsonConObjetoAnidado_DeberiaUsarRawText()
    {
        // Arrange
        var descripcionJson = "{\"objeto\": {\"nested\": \"valor\"}}";

        // Act
        var resultado = DescripcionJsonHelper.ParsearCamposDinamicos(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.Count);
        Assert.Contains("nested", resultado["objeto"]!.ToString()!);
    }

    #endregion

    #region ConcatenarZonificacion

    [Fact]
    public void ConcatenarZonificacion_ConJsonValido_DeberiaConcatenarValoresString()
    {
        // Arrange
        var descripcionJson = "{\"region\": \"REGION 04 SIERRA CENTRO\", \"zona\": \"ZONA SIERRA CENTRO\", \"agencia\": \"530 AG.ATAHUALPA\"}";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("REGION 04 SIERRA CENTRO / ZONA SIERRA CENTRO / 530 AG.ATAHUALPA", resultado);
    }

    [Fact]
    public void ConcatenarZonificacion_ConJsonConUnSoloValor_DeberiaRetornarEseValor()
    {
        // Arrange
        var descripcionJson = "{\"region\": \"REGION 01\"}";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("REGION 01", resultado);
    }

    [Fact]
    public void ConcatenarZonificacion_ConJsonConValoresNoString_DeberiaOmitirValoresNoString()
    {
        // Arrange
        var descripcionJson = "{\"region\": \"REGION 01\", \"numero\": 123, \"booleano\": true, \"zona\": \"ZONA SUR\"}";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("REGION 01 / ZONA SUR", resultado);
    }

    [Fact]
    public void ConcatenarZonificacion_ConJsonConValoresStringVacios_DeberiaOmitirValoresVacios()
    {
        // Arrange
        var descripcionJson = "{\"region\": \"REGION 01\", \"zona\": \"\", \"agencia\": \"   \", \"sucursal\": \"SUCURSAL 01\"}";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("REGION 01 / SUCURSAL 01", resultado);
    }

    [Fact]
    public void ConcatenarZonificacion_ConJsonVacio_DeberiaRetornarNull()
    {
        // Arrange
        var descripcionJson = "{}";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ConcatenarZonificacion_ConJsonSinValoresString_DeberiaRetornarNull()
    {
        // Arrange
        var descripcionJson = "{\"numero\": 123, \"booleano\": true}";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ConcatenarZonificacion_ConStringNull_DeberiaRetornarNull()
    {
        // Arrange
        string? descripcionJson = null;

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ConcatenarZonificacion_ConStringVacio_DeberiaRetornarNull()
    {
        // Arrange
        var descripcionJson = "";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ConcatenarZonificacion_ConStringSoloEspacios_DeberiaRetornarNull()
    {
        // Arrange
        var descripcionJson = "   ";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ConcatenarZonificacion_ConJsonInvalidoNoEmpiezaConLlave_DeberiaRetornarNullYLoggearWarning()
    {
        // Arrange
        var descripcionJson = "texto plano no json";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson, _mockLogger.Object);

        // Assert
        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("DESCRIPCION_JSON no es un JSON válido")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public void ConcatenarZonificacion_ConJsonMalformado_DeberiaRetornarNullYLoggearError()
    {
        // Arrange
        var descripcionJson = "{\"region\": \"REGION 01\""; // JSON incompleto

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson, _mockLogger.Object);

        // Assert
        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error al parsear DESCRIPCION_JSON para concatenar zonificación")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public void ConcatenarZonificacion_ConJsonConEspaciosAlrededor_DeberiaProcesarCorrectamente()
    {
        // Arrange
        var descripcionJson = "   {\"region\": \"REGION 01\", \"zona\": \"ZONA SUR\"}   ";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("REGION 01 / ZONA SUR", resultado);
    }

    [Fact]
    public void ConcatenarZonificacion_ConJsonConValorNull_DeberiaOmitirValoresNull()
    {
        // Arrange
        var descripcionJson = "{\"region\": \"REGION 01\", \"zona\": null, \"agencia\": \"530 AG.ATAHUALPA\"}";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("REGION 01 / 530 AG.ATAHUALPA", resultado);
    }

    [Fact]
    public void ConcatenarZonificacion_ConOrdenPreservado_DeberiaMantenerOrdenDelJson()
    {
        // Arrange
        var descripcionJson = "{\"primero\": \"PRIMERO\", \"segundo\": \"SEGUNDO\", \"tercero\": \"TERCERO\"}";

        // Act
        var resultado = DescripcionJsonHelper.ConcatenarZonificacion(descripcionJson);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("PRIMERO / SEGUNDO / TERCERO", resultado);
    }

    #endregion
}
