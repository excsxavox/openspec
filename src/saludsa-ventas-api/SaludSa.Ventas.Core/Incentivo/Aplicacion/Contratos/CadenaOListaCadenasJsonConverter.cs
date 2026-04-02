using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Permite deserializar un mismo campo como cadena única o como arreglo de cadenas (filtros dinámicos / reportes).
/// </summary>
public sealed class CadenaOListaCadenasJsonConverter : JsonConverter<List<string>?>
{
    /// <inheritdoc />
    public override List<string>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.Null => null,
            JsonTokenType.String => LeerCadenaUnica(ref reader),
            JsonTokenType.StartArray => LeerArreglo(ref reader),
            JsonTokenType.Number => new List<string> { reader.GetInt64().ToString(System.Globalization.CultureInfo.InvariantCulture) },
            _ => throw new JsonException($"No se puede convertir token {reader.TokenType} a lista de cadenas.")
        };
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, List<string>? value, JsonSerializerOptions options)
    {
        if (value == null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStartArray();
        foreach (var s in value)
        {
            writer.WriteStringValue(s);
        }

        writer.WriteEndArray();
    }

    private static List<string>? LeerCadenaUnica(ref Utf8JsonReader reader)
    {
        var s = reader.GetString();
        if (string.IsNullOrWhiteSpace(s))
        {
            return new List<string>();
        }

        return new List<string> { s.Trim() };
    }

    private static List<string> LeerArreglo(ref Utf8JsonReader reader)
    {
        var lista = new List<string>();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.String:
                    var s = reader.GetString();
                    if (!string.IsNullOrWhiteSpace(s))
                    {
                        lista.Add(s.Trim());
                    }

                    break;
                case JsonTokenType.Number:
                    if (reader.TryGetInt64(out var n))
                    {
                        lista.Add(n.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    }

                    break;
                default:
                    reader.Skip();
                    break;
            }
        }

        return lista;
    }
}
