using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para serializar y deserializar DetalleEstructura
/// </summary>
public static class DetalleEstructuraHelper
{
    private const string MensajeErrorFormatearDetalleEstructuraFicha =
        "Error al deserializar DetalleEstructura para formato de ficha; se muestra el texto original.";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    /// <summary>
    /// Serializa DetalleEstructura a JSON string para guardar en la base de datos
    /// </summary>
    public static string? Serializar(List<DetalleEstructuraItemDto>? detalleEstructura)
    {
        if (detalleEstructura == null)
        {
            return null;
        }

        // Permitir arrays vacíos - se serializan como "[]"
        if (detalleEstructura.Count == 0)
        {
            return "[]";
        }

        try
        {
            var json = JsonSerializer.Serialize(detalleEstructura, JsonOptions);
            return json;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Error al serializar DetalleEstructura a JSON.", ex);
        }
    }

    /// <summary>
    /// Deserializa JSON string a DetalleEstructura para leer de la base de datos
    /// </summary>
    public static List<DetalleEstructuraItemDto>? Deserializar(string? detalleEstructuraJson)
    {
        if (string.IsNullOrWhiteSpace(detalleEstructuraJson))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<List<DetalleEstructuraItemDto>>(detalleEstructuraJson, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Error al deserializar DetalleEstructura desde JSON.", ex);
        }
    }

    /// <summary>
    /// Convierte el JSON guardado en <c>DetalleEstructura</c> a texto legible para pantallas (p. ej. ficha cliente):
    /// cada ítem como «Parte: materiales activos». Si la cadena no es un JSON de lista válido, devuelve el texto recortado (compatibilidad con valores planos).
    /// </summary>
    /// <param name="detalleEstructuraJson">JSON serializado con <see cref="Serializar"/> o texto plano legado.</param>
    /// <param name="loggerEventGrid">Puerto de logging opcional; si se indica, se registra un error cuando falle la deserialización.</param>
    /// <returns>Cadena para mostrar, o <c>null</c> si la entrada es vacía o solo <c>[]</c>.</returns>
    public static string? FormatearComoTextoLegibleParaFicha(
        string? detalleEstructuraJson,
        ILoggerPort? loggerEventGrid = null)
    {
        if (string.IsNullOrWhiteSpace(detalleEstructuraJson))
        {
            return null;
        }

        var trimmed = detalleEstructuraJson.Trim();
        if (trimmed == "[]")
        {
            return null;
        }

        try
        {
            var items = JsonSerializer.Deserialize<List<DetalleEstructuraItemDto>>(trimmed, JsonOptions);
            if (items == null || items.Count == 0)
            {
                return trimmed;
            }

            var lineas = new List<string>(items.Count);
            foreach (var item in items)
            {
                lineas.Add($"{item.Parte}: {ObtenerMaterialesTexto(item)}");
            }

            return string.Join(Environment.NewLine, lineas);
        }
        catch (JsonException ex)
        {
            loggerEventGrid?.Error(MensajeErrorFormatearDetalleEstructuraFicha, ex);
            return trimmed;
        }
    }

    /// <summary>
    /// Lista los materiales marcados como verdadero en un ítem de detalle de estructura.
    /// </summary>
    private static string ObtenerMaterialesTexto(DetalleEstructuraItemDto item)
    {
        var materiales = new List<string>(5);
        if (item.Hormigon)
        {
            materiales.Add("Hormigón");
        }

        if (item.Metalica)
        {
            materiales.Add("Metálica");
        }

        if (item.Madera)
        {
            materiales.Add("Madera");
        }

        if (item.LadrilloBloque)
        {
            materiales.Add("Ladrillo/Bloque");
        }

        if (item.Eternit)
        {
            materiales.Add("Eternit");
        }

        return materiales.Count > 0 ? string.Join(", ", materiales) : "Ninguno";
    }
}
