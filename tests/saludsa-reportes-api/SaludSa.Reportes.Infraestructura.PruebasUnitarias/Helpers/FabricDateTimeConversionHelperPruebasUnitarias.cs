using System.Globalization;
using Reportes.Infraestructura.Helpers;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="FabricDateTimeConversionHelper"/>.
/// </summary>
public class FabricDateTimeConversionHelperPruebasUnitarias
{
    #region StringADateTimeNullable

    [Fact]
    public void StringADateTimeNullable_ConNull_DeberiaRetornarNull()
    {
        var resultado = FabricDateTimeConversionHelper.StringADateTimeNullable(null);
        Assert.Null(resultado);
    }

    [Fact]
    public void StringADateTimeNullable_ConCadenaVacia_DeberiaRetornarNull()
    {
        var resultado = FabricDateTimeConversionHelper.StringADateTimeNullable("");
        Assert.Null(resultado);
    }

    [Fact]
    public void StringADateTimeNullable_ConSoloEspacios_DeberiaRetornarNull()
    {
        var resultado = FabricDateTimeConversionHelper.StringADateTimeNullable("   ");
        Assert.Null(resultado);
    }

    [Fact]
    public void StringADateTimeNullable_ConFormatoIsoRoundTrip_DeberiaParsearYRetornarFechaConKindUnspecified()
    {
        var iso = "2024-03-19T12:00:00.0000000";
        var resultado = FabricDateTimeConversionHelper.StringADateTimeNullable(iso);
        Assert.NotNull(resultado);
        Assert.Equal(2024, resultado!.Value.Year);
        Assert.Equal(3, resultado.Value.Month);
        Assert.Equal(19, resultado.Value.Day);
        Assert.Equal(12, resultado.Value.Hour);
        Assert.Equal(DateTimeKind.Unspecified, resultado.Value.Kind);
    }

    [Fact]
    public void StringADateTimeNullable_ConFechaCortaInvariante_DeberiaParsear()
    {
        var fecha = "03/19/2024";
        var resultado = FabricDateTimeConversionHelper.StringADateTimeNullable(fecha);
        Assert.NotNull(resultado);
        Assert.Equal(2024, resultado!.Value.Year);
        Assert.Equal(3, resultado.Value.Month);
        Assert.Equal(19, resultado.Value.Day);
    }

    [Fact]
    public void StringADateTimeNullable_ConFechaYEspacios_DeberiaTrimearYParsear()
    {
        var fecha = "  2024-03-19  ";
        var resultado = FabricDateTimeConversionHelper.StringADateTimeNullable(fecha);
        Assert.NotNull(resultado);
        Assert.Equal(new DateTime(2024, 3, 19), resultado!.Value.Date);
    }

    [Fact]
    public void StringADateTimeNullable_ConCadenaInvalida_DeberiaRetornarNull()
    {
        var resultado = FabricDateTimeConversionHelper.StringADateTimeNullable("no-es-fecha");
        Assert.Null(resultado);
    }

    [Fact]
    public void StringADateTimeNullable_ConCadenaVaciaEntreComillas_DeberiaRetornarNull()
    {
        var resultado = FabricDateTimeConversionHelper.StringADateTimeNullable("\"\"");
        Assert.Null(resultado);
    }

    #endregion

    #region DateTimeNullableAString

    [Fact]
    public void DateTimeNullableAString_ConNull_DeberiaRetornarNull()
    {
        var resultado = FabricDateTimeConversionHelper.DateTimeNullableAString(null);
        Assert.Null(resultado);
    }

    [Fact]
    public void DateTimeNullableAString_ConFecha_DeberiaRetornarFormatoIsoRoundTrip()
    {
        var fecha = new DateTime(2024, 3, 19, 14, 30, 0, DateTimeKind.Unspecified);
        var resultado = FabricDateTimeConversionHelper.DateTimeNullableAString(fecha);
        Assert.NotNull(resultado);
        Assert.Contains("2024", resultado);
        Assert.Contains("03", resultado);
        Assert.Contains("19", resultado);
        Assert.Contains("14", resultado);
        Assert.Contains("30", resultado);
        var roundTrip = DateTime.Parse(resultado!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        Assert.Equal(fecha.Year, roundTrip.Year);
        Assert.Equal(fecha.Month, roundTrip.Month);
        Assert.Equal(fecha.Day, roundTrip.Day);
        Assert.Equal(fecha.Hour, roundTrip.Hour);
        Assert.Equal(fecha.Minute, roundTrip.Minute);
    }

    [Fact]
    public void DateTimeNullableAString_ConFechaYVolverAParsear_DeberiaSerConsistente()
    {
        var fecha = new DateTime(2026, 1, 15, 8, 0, 0);
        var comoString = FabricDateTimeConversionHelper.DateTimeNullableAString(fecha);
        var deVuelta = FabricDateTimeConversionHelper.StringADateTimeNullable(comoString);
        Assert.NotNull(deVuelta);
        Assert.Equal(fecha.Date, deVuelta!.Value.Date);
        Assert.Equal(fecha.Hour, deVuelta.Value.Hour);
    }

    #endregion
}
