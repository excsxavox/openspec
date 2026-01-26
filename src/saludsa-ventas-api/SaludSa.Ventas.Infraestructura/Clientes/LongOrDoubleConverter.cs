using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Convertidor JSON que acepta números como int, long o double y los convierte a long
/// Necesario porque Affinity puede devolver IDs como double (ej: 19.0 en lugar de 19)
/// </summary>
public class LongOrDoubleConverter : JsonConverter<long>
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
        catch (Exception)
        {
            // Ignorar excepciones de deserialización y retornar valor por defecto
            // Esto permite que el converter maneje valores inválidos de forma segura
            // No se loguea aquí porque este converter se usa durante la deserialización
            // y registrar errores aquí podría causar loops infinitos de logging
        }

        return 0;
    }

    public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value);
    }
}
