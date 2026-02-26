using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Compartido.Utilities.JsonConverters;

/// <summary>
/// Convertidor JSON que acepta números como entero, long o double y los convierte a int.
/// Necesario cuando APIs externas (ej. Affinity) devuelven IDs como double (ej. 3.0 en lugar de 3).
/// </summary>
public class IntOrDoubleJsonConverter : JsonConverter<int>
{
    /// <summary>
    /// Lee un valor JSON y lo convierte a int, aceptando número entero, long o double.
    /// </summary>
    /// <param name="reader">Lector JSON.</param>
    /// <param name="typeToConvert">Tipo a convertir.</param>
    /// <param name="options">Opciones del serializador.</param>
    /// <returns>Valor entero.</returns>
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        try
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Number:
                    if (reader.TryGetInt32(out var intValue))
                    {
                        return intValue;
                    }

                    if (reader.TryGetInt64(out var longValue))
                    {
                        return (int)longValue;
                    }

                    if (reader.TryGetDouble(out var doubleValue))
                    {
                        return (int)doubleValue;
                    }

                    break;

                case JsonTokenType.String:
                    var stringValue = reader.GetString();
                    if (!string.IsNullOrWhiteSpace(stringValue) && int.TryParse(stringValue, out var parsedValue))
                    {
                        return parsedValue;
                    }

                    break;

                case JsonTokenType.Null:
                    return 0;
            }
        }
        catch
        {
            // Ignorar excepciones de deserialización y retornar valor por defecto.
        }

        return 0;
    }

    /// <summary>
    /// Escribe el valor int como número JSON.
    /// </summary>
    /// <param name="writer">Escritor JSON.</param>
    /// <param name="value">Valor a escribir.</param>
    /// <param name="options">Opciones del serializador.</param>
    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }
}
