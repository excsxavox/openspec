using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.ConexionExterna.Core.Aplicacion.Contratos;

/// <summary>
/// Deserializa <c>incident_number</c> desde CustomerSupport cuando viene como número o como texto (ej. <c>"1077_1"</c>).
/// </summary>
public sealed class IncidentNumberCustomerSupportJsonConverter : JsonConverter<string>
{
    /// <inheritdoc />
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString() ?? string.Empty,
            JsonTokenType.Number => reader.TryGetInt64(out var entero)
                ? entero.ToString(CultureInfo.InvariantCulture)
                : reader.GetDouble().ToString(CultureInfo.InvariantCulture),
            JsonTokenType.Null => string.Empty,
            _ => throw new JsonException(
                $"Token JSON no soportado para incident_number: {reader.TokenType}.")
        };
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value ?? string.Empty);
    }
}
