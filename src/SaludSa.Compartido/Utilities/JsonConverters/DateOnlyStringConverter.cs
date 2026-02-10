using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Compartido.Utilities.JsonConverters;

/// <summary>
/// Converter JSON que acepta fechas en formato ISO 8601 y las serializa como "dd-MM-yyyy"
/// 
/// Al deserializar: acepta fechas en formato ISO 8601 (ej: "2026-02-06T15:45:03.659Z")
/// Al serializar: formatea la fecha como "dd-MM-yyyy" (ej: "06-02-2026")
/// </summary>
public class DateOnlyStringConverter : JsonConverter<DateTime?>
{
    /// <summary>
    /// Deserializa una fecha desde formato ISO 8601 o "dd-MM-yyyy"
    /// </summary>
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

            // Intentar parsear como ISO 8601 primero
            if (DateTime.TryParse(stringValue, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var isoDate))
            {
                return isoDate;
            }

            // Intentar parsear como "dd-MM-yyyy"
            if (DateTime.TryParseExact(stringValue, "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var formattedDate))
            {
                return formattedDate;
            }

            // Intentar parsear como "dd/MM/yyyy" (formato alternativo)
            if (DateTime.TryParseExact(stringValue, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var formattedDate2))
            {
                return formattedDate2;
            }
        }

        if (reader.TokenType == JsonTokenType.String && reader.TryGetDateTime(out var dateTime))
        {
            return dateTime;
        }

        return null;
    }

    /// <summary>
    /// Serializa una fecha como "dd-MM-yyyy"
    /// </summary>
    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (value.HasValue)
        {
            writer.WriteStringValue(value.Value.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture));
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}
