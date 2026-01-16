using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

/// <summary>
/// Converter JSON que acepta tanto números como strings y los convierte a long
/// </summary>
public class LongOrStringConverter : JsonConverter<long>
{
    public override long Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        try
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Number:
                    if (reader.TryGetInt64(out var longValue))
                        return longValue;
                    if (reader.TryGetInt32(out var intValue))
                        return intValue;
                    if (reader.TryGetDouble(out var doubleValue))
                        return (long)doubleValue;
                    break;

                case JsonTokenType.String:
                    var stringValue = reader.GetString();
                    if (!string.IsNullOrWhiteSpace(stringValue) && long.TryParse(stringValue, out var parsedValue))
                        return parsedValue;
                    break;

                case JsonTokenType.Null:
                    return 0;
            }
        }
        catch
        {
            // Ignorar excepciones de deserialización y retornar valor por defecto
            // Esto permite que el converter maneje valores inválidos de forma segura
        }

        return 0;
    }

    public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }
}

/// <summary>
/// Converter JSON que acepta tanto números como strings y los convierte a int
/// </summary>
public class IntOrStringConverter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        try
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Number:
                    if (reader.TryGetInt32(out var intValue))
                        return intValue;
                    if (reader.TryGetInt64(out var longValue))
                        return (int)longValue;
                    if (reader.TryGetDouble(out var doubleValue))
                        return (int)doubleValue;
                    break;

                case JsonTokenType.String:
                    var stringValue = reader.GetString();
                    if (!string.IsNullOrWhiteSpace(stringValue) && int.TryParse(stringValue, out var parsedValue))
                        return parsedValue;
                    break;

                case JsonTokenType.Null:
                    return 0;
            }
        }
        catch
        {
            // Ignorar excepciones de deserialización y retornar valor por defecto
            // Esto permite que el converter maneje valores inválidos de forma segura
        }

        return 0;
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }
}
