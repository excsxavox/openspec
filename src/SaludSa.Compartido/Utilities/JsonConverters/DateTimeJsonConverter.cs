using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Compartido.Utilities.JsonConverters;

/// <summary>
/// Converter JSON para DateTime: serializa en dd/MM/yyyy; al deserializar ISO 8601 usa <see cref="DateTimeStyles.RoundtripKind"/>
/// para conservar <c>Z</c> como <see cref="DateTimeKind.Utc"/> (evita desfase del día calendario al convertir a hora local del servidor).
/// </summary>
public class DateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var stringValue = reader.GetString();
            if (!string.IsNullOrWhiteSpace(stringValue))
            {
                // Intentar parsear con formato dd/MM/yyyy
                if (DateTime.TryParseExact(stringValue, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
                {
                    return fecha;
                }
                // ISO 8601: RoundtripKind conserva Z/offset como Utc (None convertía a hora local y desplazaba el día calendario).
                if (DateTime.TryParse(stringValue, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fechaIso))
                {
                    return fechaIso;
                }
            }
        }
        else if (reader.TokenType == JsonTokenType.Null)
        {
            return default;
        }

        throw new JsonException($"No se pudo convertir el valor a DateTime: {reader.GetString()}");
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
    }
}

/// <summary>
/// Converter JSON para DateTime? que serializa fechas en formato dd/MM/yyyy
/// </summary>
public class NullableDateTimeJsonConverter : JsonConverter<DateTime?>
{
    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            var stringValue = reader.GetString();
            if (string.IsNullOrWhiteSpace(stringValue))
            {
                return null;
            }

            // Intentar parsear con formato dd/MM/yyyy
            if (DateTime.TryParseExact(stringValue, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            {
                return fecha;
            }
            // ISO 8601: RoundtripKind conserva Z/offset como Utc (None convertía a hora local y desplazaba el día calendario).
            if (DateTime.TryParse(stringValue, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var fechaIso))
            {
                return fechaIso;
            }
        }

        throw new JsonException($"No se pudo convertir el valor a DateTime?: {reader.GetString()}");
    }

    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (value.HasValue)
        {
            writer.WriteStringValue(value.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}
