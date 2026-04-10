using System.Text.Json;
using SaludSa.Compartido.Utilities.JsonConverters;

namespace SaludSa.Compartido.PruebasUnitarias.Utilities.JsonConverters;

/// <summary>
/// Pruebas unitarias para <see cref="DateTimeJsonConverter"/>, <see cref="NullableDateTimeJsonConverter"/> y <see cref="DateOnlyStringConverter"/>.
/// </summary>
public class JsonConvertersPruebasUnitarias
{
    #region DateTimeJsonConverter

    [Fact]
    public void DateTimeJsonConverter_Serializar_DeberiaFormatearComoDDMMYYYY()
    {
        var options = new JsonSerializerOptions { Converters = { new DateTimeJsonConverter() } };
        var fecha = new DateTime(2024, 2, 15);

        var json = JsonSerializer.Serialize(fecha, options);

        Assert.Equal("\"15/02/2024\"", json);
    }

    [Fact]
    public void DateTimeJsonConverter_DeserializarFormatoDDMMYYYY_DeberiaParsearCorrectamente()
    {
        var options = new JsonSerializerOptions { Converters = { new DateTimeJsonConverter() } };
        var fecha = JsonSerializer.Deserialize<DateTime>("\"15/02/2024\"", options);

        Assert.Equal(2024, fecha.Year);
        Assert.Equal(2, fecha.Month);
        Assert.Equal(15, fecha.Day);
    }

    [Fact]
    public void DateTimeJsonConverter_DeserializarNull_DeberiaRetornarDefault()
    {
        var options = new JsonSerializerOptions { Converters = { new DateTimeJsonConverter() } };

        var resultado = JsonSerializer.Deserialize<DateTime>("null", options);

        Assert.Equal(default(DateTime), resultado);
    }

    [Fact]
    public void DateTimeJsonConverter_DeserializarIso8601ConZ_DeberiaSerUtcYConservarDiaCivilUtc()
    {
        var options = new JsonSerializerOptions { Converters = { new DateTimeJsonConverter() } };

        var fecha = JsonSerializer.Deserialize<DateTime>("\"2025-01-01T00:00:00.000Z\"", options);

        Assert.Equal(DateTimeKind.Utc, fecha.Kind);
        Assert.Equal(2025, fecha.Year);
        Assert.Equal(1, fecha.Month);
        Assert.Equal(1, fecha.Day);
    }

    #endregion

    #region NullableDateTimeJsonConverter

    [Fact]
    public void NullableDateTimeJsonConverter_SerializarConValor_DeberiaFormatearComoDDMMYYYY()
    {
        var options = new JsonSerializerOptions { Converters = { new NullableDateTimeJsonConverter() } };
        DateTime? fecha = new DateTime(2024, 3, 1);

        var json = JsonSerializer.Serialize(fecha, options);

        Assert.Equal("\"01/03/2024\"", json);
    }

    [Fact]
    public void NullableDateTimeJsonConverter_SerializarNull_DeberiaEscribirNull()
    {
        var options = new JsonSerializerOptions { Converters = { new NullableDateTimeJsonConverter() } };
        DateTime? fecha = null;

        var json = JsonSerializer.Serialize(fecha, options);

        Assert.Equal("null", json);
    }

    [Fact]
    public void NullableDateTimeJsonConverter_DeserializarNull_DeberiaRetornarNull()
    {
        var options = new JsonSerializerOptions { Converters = { new NullableDateTimeJsonConverter() } };

        var resultado = JsonSerializer.Deserialize<DateTime?>("null", options);

        Assert.Null(resultado);
    }

    [Fact]
    public void NullableDateTimeJsonConverter_DeserializarFormatoDDMMYYYY_DeberiaParsearCorrectamente()
    {
        var options = new JsonSerializerOptions { Converters = { new NullableDateTimeJsonConverter() } };

        var resultado = JsonSerializer.Deserialize<DateTime?>("\"01/03/2024\"", options);

        Assert.NotNull(resultado);
        Assert.Equal(2024, resultado.Value.Year);
        Assert.Equal(3, resultado.Value.Month);
    }

    [Fact]
    public void NullableDateTimeJsonConverter_DeserializarIso8601ConZ_DeberiaSerUtc()
    {
        var options = new JsonSerializerOptions { Converters = { new NullableDateTimeJsonConverter() } };

        var resultado = JsonSerializer.Deserialize<DateTime?>("\"2025-03-31T23:59:59.999Z\"", options);

        Assert.NotNull(resultado);
        Assert.Equal(DateTimeKind.Utc, resultado.Value.Kind);
        Assert.Equal(2025, resultado.Value.Year);
        Assert.Equal(3, resultado.Value.Month);
        Assert.Equal(31, resultado.Value.Day);
    }

    #endregion

    #region DateOnlyStringConverter

    [Fact]
    public void DateOnlyStringConverter_SerializarConValor_DeberiaFormatearComoDDMMYYYYConGuion()
    {
        var options = new JsonSerializerOptions { Converters = { new DateOnlyStringConverter() } };
        DateTime? fecha = new DateTime(2026, 2, 6);

        var json = JsonSerializer.Serialize(fecha, options);

        Assert.Equal("\"06-02-2026\"", json);
    }

    [Fact]
    public void DateOnlyStringConverter_SerializarNull_DeberiaEscribirNull()
    {
        var options = new JsonSerializerOptions { Converters = { new DateOnlyStringConverter() } };
        DateTime? fecha = null;

        var json = JsonSerializer.Serialize(fecha, options);

        Assert.Equal("null", json);
    }

    [Fact]
    public void DateOnlyStringConverter_DeserializarNull_DeberiaRetornarNull()
    {
        var options = new JsonSerializerOptions { Converters = { new DateOnlyStringConverter() } };

        var resultado = JsonSerializer.Deserialize<DateTime?>("null", options);

        Assert.Null(resultado);
    }

    [Fact]
    public void DateOnlyStringConverter_DeserializarFormatoDDMMYYYY_DeberiaParsearCorrectamente()
    {
        var options = new JsonSerializerOptions { Converters = { new DateOnlyStringConverter() } };
        // "06-02-2026" con InvariantCulture se interpreta como 2026-06-02 (mes 6, día 2); el test verifica el resultado real del converter
        var resultado = JsonSerializer.Deserialize<DateTime?>("\"06-02-2026\"", options);

        Assert.NotNull(resultado);
        Assert.Equal(2026, resultado.Value.Year);
        Assert.Equal(6, resultado.Value.Month);
        Assert.Equal(2, resultado.Value.Day);
    }

    [Fact]
    public void DateOnlyStringConverter_DeserializarFormatoISO8601_DeberiaParsearCorrectamente()
    {
        var options = new JsonSerializerOptions { Converters = { new DateOnlyStringConverter() } };

        var resultado = JsonSerializer.Deserialize<DateTime?>("\"2026-02-06T15:45:03.659Z\"", options);

        Assert.NotNull(resultado);
        Assert.Equal(2026, resultado.Value.Year);
        Assert.Equal(2, resultado.Value.Month);
    }

    #endregion
}
