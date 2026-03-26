using System.Text.Json;
using System.Text.Json.Serialization;

namespace SaludSa.Catalogos.Infraestructura.Adaptadores;

/// <summary>
/// Convertidor JSON que convierte números flotantes (1.0, 2.0) a enteros (1, 2) SOLO en campos de ID
/// Affinity devuelve IDs como floats, pero queremos mostrarlos como enteros
/// Otros campos numéricos (precios, montos, etc.) mantienen su formato decimal
/// </summary>
public class ConvertidorJsonFlotanteAEntero : JsonConverter<JsonElement>
{
    public override JsonElement Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return JsonDocument.ParseValue(ref reader).RootElement.Clone();
    }

    public override void Write(Utf8JsonWriter writer, JsonElement value, JsonSerializerOptions options)
    {
        EscribirElemento(writer, value, null);
    }

    private static void EscribirElemento(Utf8JsonWriter writer, JsonElement elemento, string? nombrePropiedad)
    {
        switch (elemento.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var propiedad in elemento.EnumerateObject())
                {
                    writer.WritePropertyName(propiedad.Name);
                    EscribirElemento(writer, propiedad.Value, propiedad.Name);
                }
                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var elementoArray in elemento.EnumerateArray())
                {
                    EscribirElemento(writer, elementoArray, null);
                }
                writer.WriteEndArray();
                break;

            case JsonValueKind.Number:
                if (elemento.TryGetDouble(out var valorDouble) && 
                    EsCampoId(nombrePropiedad) && 
                    Math.Abs(valorDouble - Math.Floor(valorDouble)) < double.Epsilon)
                {
                    writer.WriteNumberValue((long)valorDouble);
                }
                else
                {
                    elemento.WriteTo(writer);
                }
                break;

            default:
                elemento.WriteTo(writer);
                break;
        }
    }

    private static bool EsCampoId(string? nombrePropiedad)
    {
        if (string.IsNullOrEmpty(nombrePropiedad))
            return false;

        var nombre = nombrePropiedad.ToLowerInvariant();

        return nombre == "id" || 
               nombre.EndsWith("_id") || 
               (nombre.EndsWith("id") && nombre.Length > 2);
    }
}

