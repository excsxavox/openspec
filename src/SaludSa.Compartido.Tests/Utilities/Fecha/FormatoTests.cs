using SaludSa.Compartido.Utilities;
using SaludSa.Compartido.Utilities.Fecha;
using Xunit;

namespace SaludSa.Compartido.Tests.Utilities.Fecha;

/// <summary>
/// Pruebas unitarias para <see cref="Formato"/> (fechas).
/// </summary>
public class FormatoTests
{
    [Fact]
    public void DateToString_FechaNull_DevuelveNull()
    {
        var resultado = Formato.DateToString(null);
        Assert.Null(resultado);
    }

    [Fact]
    public void DateToString_FechaValida_DevuelveFormatoDDMMYYYY()
    {
        var fecha = new DateTime(2025, 2, 15, 10, 30, 0);
        var resultado = Formato.DateToString(fecha);
        Assert.Equal("15/02/2025", resultado);
    }

    [Fact]
    public void DateTimeToString_FechaNull_DevuelveNull()
    {
        var resultado = Formato.DateTimeToString(null);
        Assert.Null(resultado);
    }

    [Fact]
    public void DateTimeToString_FechaValida_DevuelveFormatoDDMMYYYYHHmmss()
    {
        var fecha = new DateTime(2025, 2, 15, 14, 30, 45);
        var resultado = Formato.DateTimeToString(fecha);
        Assert.Equal("15/02/2025 14:30:45", resultado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void StringToDateTime_StringNuloOVacio_DevuelveNull(string? fechaStr)
    {
        var resultado = Formato.StringToDateTime(fechaStr);
        Assert.Null(resultado);
    }

    [Fact]
    public void StringToDateTime_FormatoSoloFecha_ConvierteYEstableceFinDelDia()
    {
        var resultado = Formato.StringToDateTime("15/02/2025");
        Assert.NotNull(resultado);
        Assert.Equal(15, resultado!.Value.Day);
        Assert.Equal(2, resultado.Value.Month);
        Assert.Equal(2025, resultado.Value.Year);
        Assert.Equal(23, resultado.Value.Hour);
        Assert.Equal(59, resultado.Value.Minute);
        Assert.Equal(59, resultado.Value.Second);
    }

    [Fact]
    public void StringToDateTime_FormatoFechaYHora_ConvierteCorrectamente()
    {
        var resultado = Formato.StringToDateTime("15/02/2025 14:30:45");
        Assert.NotNull(resultado);
        Assert.Equal(15, resultado!.Value.Day);
        Assert.Equal(2, resultado.Value.Month);
        Assert.Equal(2025, resultado.Value.Year);
        Assert.Equal(14, resultado.Value.Hour);
        Assert.Equal(30, resultado.Value.Minute);
        Assert.Equal(45, resultado.Value.Second);
    }

    [Fact]
    public void StringToDateTime_FormatoIncorrecto_LanzaArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => Formato.StringToDateTime("2025-02-15"));
        Assert.Contains("formato", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void StringToDateTime_AnioFueraDeRango_LanzaArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => Formato.StringToDateTime("15/02/1899"));
        Assert.Contains("rango", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NormalizarFechaString_StringNuloOVacio_DevuelveNull(string? fechaStr)
    {
        var resultado = Formato.NormalizarFechaString(fechaStr);
        Assert.Null(resultado);
    }

    [Fact]
    public void NormalizarFechaString_YaFormatoDDMMYYYY_DevuelveIgual()
    {
        var resultado = Formato.NormalizarFechaString("15/02/2025");
        Assert.Equal("15/02/2025", resultado);
    }

    [Fact]
    public void NormalizarFechaString_FormatoIso_ConvierteADDMMYYYY()
    {
        var resultado = Formato.NormalizarFechaString("2025-02-15");
        Assert.Equal("15/02/2025", resultado);
    }
}
