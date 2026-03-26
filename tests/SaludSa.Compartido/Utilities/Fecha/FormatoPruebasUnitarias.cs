using SaludSa.Compartido.Utilities.Fecha;

namespace SaludSa.Compartido.PruebasUnitarias.Utilities.Fecha;

/// <summary>
/// Pruebas unitarias para <see cref="Formato"/>.
/// </summary>
public class FormatoPruebasUnitarias
{
    #region DateToString

    [Fact]
    public void DateToString_ConFechaValida_DeberiaRetornarFormatoCorrecto()
    {
        // Arrange
        var fecha = new DateTime(2024, 2, 13, 14, 30, 45);

        // Act
        var resultado = Formato.DateToString(fecha);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("13/02/2024", resultado);
    }

    [Fact]
    public void DateToString_ConFechaNull_DeberiaRetornarNull()
    {
        // Arrange
        DateTime? fecha = null;

        // Act
        var resultado = Formato.DateToString(fecha);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void DateToString_ConFechaConHora_DeberiaRetornarSoloFecha()
    {
        // Arrange
        var fecha = new DateTime(2024, 2, 13, 23, 59, 59);

        // Act
        var resultado = Formato.DateToString(fecha);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("13/02/2024", resultado);
        Assert.DoesNotContain("23:59:59", resultado);
    }

    #endregion

    #region DateTimeToString

    [Fact]
    public void DateTimeToString_ConFechaValida_DeberiaRetornarFormatoConHora()
    {
        // Arrange
        var fecha = new DateTime(2024, 2, 13, 14, 30, 45);

        // Act
        var resultado = Formato.DateTimeToString(fecha);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("13/02/2024 14:30:45", resultado);
    }

    [Fact]
    public void DateTimeToString_ConFechaNull_DeberiaRetornarNull()
    {
        // Arrange
        DateTime? fecha = null;

        // Act
        var resultado = Formato.DateTimeToString(fecha);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void DateTimeToString_ConFechaCompleta_DeberiaIncluirHoraMinutosYSegundos()
    {
        // Arrange
        var fecha = new DateTime(2024, 12, 31, 23, 59, 59);

        // Act
        var resultado = Formato.DateTimeToString(fecha);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("31/12/2024 23:59:59", resultado);
    }

    #endregion

    #region StringToDateTime

    [Fact]
    public void StringToDateTime_ConFormatoFechaValido_DeberiaConvertirCorrectamente()
    {
        // Arrange
        var fechaStr = "13/02/2024";

        // Act
        var resultado = Formato.StringToDateTime(fechaStr);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(2024, resultado.Value.Year);
        Assert.Equal(2, resultado.Value.Month);
        Assert.Equal(13, resultado.Value.Day);
        // Debe establecer hora a 23:59:59 cuando no viene hora
        Assert.Equal(23, resultado.Value.Hour);
        Assert.Equal(59, resultado.Value.Minute);
        Assert.Equal(59, resultado.Value.Second);
    }

    [Fact]
    public void StringToDateTime_ConFormatoFechaHoraValido_DeberiaConvertirCorrectamente()
    {
        // Arrange
        var fechaStr = "13/02/2024 14:30:45";

        // Act
        var resultado = Formato.StringToDateTime(fechaStr);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(2024, resultado.Value.Year);
        Assert.Equal(2, resultado.Value.Month);
        Assert.Equal(13, resultado.Value.Day);
        Assert.Equal(14, resultado.Value.Hour);
        Assert.Equal(30, resultado.Value.Minute);
        Assert.Equal(45, resultado.Value.Second);
    }

    [Fact]
    public void StringToDateTime_ConFormatoInvalido_DeberiaLanzarArgumentException()
    {
        // Arrange
        var fechaStr = "2024-02-13";

        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() => Formato.StringToDateTime(fechaStr));
        Assert.Contains("El formato de fecha enviado es incorrecto", ex.Message);
        Assert.Equal("fechaStr", ex.ParamName);
    }

    [Fact]
    public void StringToDateTime_ConFechaFueraDeRango_DeberiaLanzarArgumentException()
    {
        // Arrange
        var fechaStr = "13/02/1899"; // Año menor a 1900

        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() => Formato.StringToDateTime(fechaStr));
        Assert.Contains("El año de la fecha está fuera del rango válido (1900-2100)", ex.Message);
        Assert.Equal("fechaStr", ex.ParamName);
    }

    [Fact]
    public void StringToDateTime_ConAnoMayorA2100_DeberiaLanzarArgumentException()
    {
        // Arrange
        var fechaStr = "13/02/2101"; // Año mayor a 2100

        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() => Formato.StringToDateTime(fechaStr));
        Assert.Contains("El año de la fecha está fuera del rango válido (1900-2100)", ex.Message);
        Assert.Equal("fechaStr", ex.ParamName);
    }

    [Fact]
    public void StringToDateTime_ConFechaSinHora_DeberiaEstablecerHoraFinDia()
    {
        // Arrange
        var fechaStr = "01/01/2024";

        // Act
        var resultado = Formato.StringToDateTime(fechaStr);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(23, resultado.Value.Hour);
        Assert.Equal(59, resultado.Value.Minute);
        Assert.Equal(59, resultado.Value.Second);
    }

    [Fact]
    public void StringToDateTime_ConStringNull_DeberiaRetornarNull()
    {
        // Arrange
        string? fechaStr = null;

        // Act
        var resultado = Formato.StringToDateTime(fechaStr);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void StringToDateTime_ConStringVacio_DeberiaRetornarNull()
    {
        // Arrange
        var fechaStr = "";

        // Act
        var resultado = Formato.StringToDateTime(fechaStr);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void StringToDateTime_ConStringSoloEspacios_DeberiaRetornarNull()
    {
        // Arrange
        var fechaStr = "   ";

        // Act
        var resultado = Formato.StringToDateTime(fechaStr);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void StringToDateTime_ConFechaValidaEnRango_DeberiaConvertirCorrectamente()
    {
        // Arrange
        var fechaStr = "31/12/2000"; // Año 2000, dentro del rango válido

        // Act
        var resultado = Formato.StringToDateTime(fechaStr);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(2000, resultado.Value.Year);
        Assert.Equal(12, resultado.Value.Month);
        Assert.Equal(31, resultado.Value.Day);
    }

    [Fact]
    public void StringToDateTimeInicioDiaRango_ConSoloFecha_DeberiaUsarMedianoche()
    {
        var resultado = Formato.StringToDateTimeInicioDiaRango("19/03/2024");

        Assert.Equal(new DateTime(2024, 3, 19, 0, 0, 0), resultado);
    }

    [Fact]
    public void StringToDateTimeInicioDiaRango_ConFechaHora_DeberiaConservarHora()
    {
        var resultado = Formato.StringToDateTimeInicioDiaRango("19/03/2024 10:30:00");

        Assert.Equal(new DateTime(2024, 3, 19, 10, 30, 0), resultado);
    }

    [Fact]
    public void StringToDateTimeInicioDiaRango_ConNull_DeberiaLanzarArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Formato.StringToDateTimeInicioDiaRango(null!));
    }

    #endregion

    #region NormalizarFechaString

    [Fact]
    public void NormalizarFechaString_ConFormatoValido_DeberiaRetornarFormatoNormalizado()
    {
        // Arrange
        var fechaStr = "13/02/2024";

        // Act
        var resultado = Formato.NormalizarFechaString(fechaStr);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("13/02/2024", resultado);
    }

    [Fact]
    public void NormalizarFechaString_ConFormatoInvalido_DeberiaRetornarOriginal()
    {
        // Arrange
        var fechaStr = "fecha-invalida";

        // Act
        var resultado = Formato.NormalizarFechaString(fechaStr);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("fecha-invalida", resultado);
    }

    [Fact]
    public void NormalizarFechaString_ConStringNull_DeberiaRetornarNull()
    {
        // Arrange
        string? fechaStr = null;

        // Act
        var resultado = Formato.NormalizarFechaString(fechaStr);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void NormalizarFechaString_ConStringVacio_DeberiaRetornarNull()
    {
        // Arrange
        var fechaStr = "";

        // Act
        var resultado = Formato.NormalizarFechaString(fechaStr);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void NormalizarFechaString_ConFormatoDiferente_DeberiaConvertirAFormatoNormalizado()
    {
        // Arrange
        var fechaStr = "2024-02-13"; // Formato ISO

        // Act
        var resultado = Formato.NormalizarFechaString(fechaStr);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("13/02/2024", resultado);
    }

    [Fact]
    public void NormalizarFechaString_ConStringConEspacios_DeberiaTrimearYNormalizar()
    {
        // Arrange
        var fechaStr = "  13/02/2024  ";

        // Act
        var resultado = Formato.NormalizarFechaString(fechaStr);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("13/02/2024", resultado);
    }

    #endregion
}
