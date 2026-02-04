using System.Text.Json;

namespace SaludSa.Compartido.Utilities;

/// <summary>
/// Helper para opciones de serialización JSON compartidas
/// </summary>
public static class JsonSerializerOptionsHelper
{
    /// <summary>
    /// Opciones de serialización JSON con case-insensitive para deserialización
    /// </summary>
    public static JsonSerializerOptions CaseInsensitive { get; } = new()
    {
        PropertyNameCaseInsensitive = true
    };
}
