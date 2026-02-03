using System.Text.Json;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para serializar y deserializar DetalleEstructura
/// </summary>
public static class DetalleEstructuraHelper
{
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
        catch (Exception ex)
        {
            // Si falla la serialización, retornar null
            // En producción, esto debería loguearse
            System.Diagnostics.Debug.WriteLine($"Error al serializar DetalleEstructura: {ex.Message}");
            return null;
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
        catch
        {
            // Si falla la deserialización, retornar null
            return null;
        }
    }
}
