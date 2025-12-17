using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Catalogos.Infraestructura.Adaptadores;

/// <summary>
/// Converter JSON que convierte números flotantes (1.0, 2.0) a enteros (1, 2)
/// Affinity devuelve IDs como floats, pero queremos mostrarlos como enteros
/// </summary>
public class JsonFloatToIntConverter : JsonConverter<JsonElement>
{
    public override JsonElement Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // Este converter solo se usa para escribir, no para leer
        return JsonDocument.ParseValue(ref reader).RootElement.Clone();
    }

    public override void Write(Utf8JsonWriter writer, JsonElement value, JsonSerializerOptions options)
    {
        WriteElement(writer, value);
    }

    private void WriteElement(Utf8JsonWriter writer, JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in element.EnumerateObject())
                {
                    writer.WritePropertyName(property.Name);
                    WriteElement(writer, property.Value);
                }
                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                {
                    WriteElement(writer, item);
                }
                writer.WriteEndArray();
                break;

            case JsonValueKind.Number:
                // Convertir floats a ints si no tienen decimales
                if (element.TryGetDouble(out var doubleValue))
                {
                    if (doubleValue == Math.Floor(doubleValue))
                    {
                        // Es un número entero (ej: 1.0 → 1)
                        writer.WriteNumberValue((long)doubleValue);
                    }
                    else
                    {
                        // Tiene decimales reales (ej: 1.5)
                        writer.WriteNumberValue(doubleValue);
                    }
                }
                else
                {
                    // Fallback: escribir como está
                    element.WriteTo(writer);
                }
                break;

            default:
                // String, Boolean, Null, etc.
                element.WriteTo(writer);
                break;
        }
    }
}

