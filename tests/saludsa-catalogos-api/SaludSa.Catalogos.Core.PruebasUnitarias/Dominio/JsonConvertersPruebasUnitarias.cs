using System.Text.Json;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.Dominio;

/// <summary>
/// Pruebas unitarias para LongOrStringConverter e IntOrStringConverter.
/// </summary>
public class JsonConvertersPruebasUnitarias
{
    private static JsonSerializerOptions OpcionesConLongConverter()
    {
        var opts = new JsonSerializerOptions();
        opts.Converters.Add(new LongOrStringConverter());
        return opts;
    }

    private static JsonSerializerOptions OpcionesConIntConverter()
    {
        var opts = new JsonSerializerOptions();
        opts.Converters.Add(new IntOrStringConverter());
        return opts;
    }

    [Fact]
    public void LongOrStringConverter_ReadConNumeroLong_DeberiaDevolverValor()
    {
        var json = "{\"V\": 9223372036854775807}";
        var opts = OpcionesConLongConverter();
        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var reader = root.GetProperty("V");
        var bytes = JsonSerializer.SerializeToUtf8Bytes(reader);
        var readOnlySpan = new ReadOnlySpan<byte>(bytes);
        var reader2 = new Utf8JsonReader(readOnlySpan);
        reader2.Read();
        var converter = new LongOrStringConverter();
        var value = converter.Read(ref reader2, typeof(long), opts);
        Assert.Equal(9223372036854775807L, value);
    }

    [Fact]
    public void LongOrStringConverter_ReadConNumeroInt_DeberiaDevolverValor()
    {
        var json = "{\"V\": 42}";
        var elem = JsonDocument.Parse(json).RootElement.GetProperty("V");
        var opts = OpcionesConLongConverter();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(elem);
        var r = new Utf8JsonReader(bytes);
        r.Read();
        var value = new LongOrStringConverter().Read(ref r, typeof(long), opts);
        Assert.Equal(42L, value);
    }

    [Fact]
    public void LongOrStringConverter_ReadConNumeroDouble_DeberiaDevolverTruncado()
    {
        var json = "{\"V\": 3.14}";
        var elem = JsonDocument.Parse(json).RootElement.GetProperty("V");
        var opts = OpcionesConLongConverter();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(elem);
        var r = new Utf8JsonReader(bytes);
        r.Read();
        var value = new LongOrStringConverter().Read(ref r, typeof(long), opts);
        Assert.Equal(3L, value);
    }

    [Fact]
    public void LongOrStringConverter_ReadConStringNumerico_DeberiaDevolverValor()
    {
        var json = "{\"V\": \"999\"}";
        var elem = JsonDocument.Parse(json).RootElement.GetProperty("V");
        var opts = OpcionesConLongConverter();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(elem);
        var r = new Utf8JsonReader(bytes);
        r.Read();
        var value = new LongOrStringConverter().Read(ref r, typeof(long), opts);
        Assert.Equal(999L, value);
    }

    [Fact]
    public void LongOrStringConverter_ReadConNull_DeberiaDevolverCero()
    {
        var json = "{\"V\": null}";
        var elem = JsonDocument.Parse(json).RootElement.GetProperty("V");
        var opts = OpcionesConLongConverter();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(elem);
        var r = new Utf8JsonReader(bytes);
        r.Read();
        var value = new LongOrStringConverter().Read(ref r, typeof(long), opts);
        Assert.Equal(0L, value);
    }

    [Fact]
    public void LongOrStringConverter_Write_DeberiaEscribirNumero()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            new LongOrStringConverter().Write(writer, 12345L, OpcionesConLongConverter());
        }
        var json = System.Text.Encoding.UTF8.GetString(stream.ToArray());
        Assert.Equal("12345", json);
    }

    [Fact]
    public void IntOrStringConverter_ReadConNumeroInt_DeberiaDevolverValor()
    {
        var json = "{\"V\": 100}";
        var elem = JsonDocument.Parse(json).RootElement.GetProperty("V");
        var opts = OpcionesConIntConverter();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(elem);
        var r = new Utf8JsonReader(bytes);
        r.Read();
        var value = new IntOrStringConverter().Read(ref r, typeof(int), opts);
        Assert.Equal(100, value);
    }

    [Fact]
    public void IntOrStringConverter_ReadConNumeroLong_DeberiaDevolverValor()
    {
        var json = "{\"V\": 50000}";
        var elem = JsonDocument.Parse(json).RootElement.GetProperty("V");
        var opts = OpcionesConIntConverter();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(elem);
        var r = new Utf8JsonReader(bytes);
        r.Read();
        var value = new IntOrStringConverter().Read(ref r, typeof(int), opts);
        Assert.Equal(50000, value);
    }

    [Fact]
    public void IntOrStringConverter_ReadConNumeroDouble_DeberiaDevolverTruncado()
    {
        var json = "{\"V\": 6.28}";
        var elem = JsonDocument.Parse(json).RootElement.GetProperty("V");
        var opts = OpcionesConIntConverter();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(elem);
        var r = new Utf8JsonReader(bytes);
        r.Read();
        var value = new IntOrStringConverter().Read(ref r, typeof(int), opts);
        Assert.Equal(6, value);
    }

    [Fact]
    public void IntOrStringConverter_ReadConStringNumerico_DeberiaDevolverValor()
    {
        var json = "{\"V\": \"88\"}";
        var elem = JsonDocument.Parse(json).RootElement.GetProperty("V");
        var opts = OpcionesConIntConverter();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(elem);
        var r = new Utf8JsonReader(bytes);
        r.Read();
        var value = new IntOrStringConverter().Read(ref r, typeof(int), opts);
        Assert.Equal(88, value);
    }

    [Fact]
    public void IntOrStringConverter_ReadConNull_DeberiaDevolverCero()
    {
        var json = "{\"V\": null}";
        var elem = JsonDocument.Parse(json).RootElement.GetProperty("V");
        var opts = OpcionesConIntConverter();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(elem);
        var r = new Utf8JsonReader(bytes);
        r.Read();
        var value = new IntOrStringConverter().Read(ref r, typeof(int), opts);
        Assert.Equal(0, value);
    }

    [Fact]
    public void IntOrStringConverter_Write_DeberiaEscribirNumero()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            new IntOrStringConverter().Write(writer, 777, OpcionesConIntConverter());
        }
        var json = System.Text.Encoding.UTF8.GetString(stream.ToArray());
        Assert.Equal("777", json);
    }
}
