using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// DTOs para deserializar respuestas del catálogo de Affinity
/// </summary>
public static class AffinityDtos
{
    /// <summary>
    /// DTO para deserializar la respuesta de provincias del catálogo de Affinity
    /// El campo 'id' puede venir como int, long o double desde el JSON de Affinity (ej: 19.0)
    /// </summary>
    public sealed class ProvinciaDto
    {
        [JsonPropertyName("id")]
        [JsonConverter(typeof(LongOrDoubleConverter))]
        public long Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("code")]
        public string? Code { get; set; }
    }

    /// <summary>
    /// DTO para deserializar la respuesta de ciudades del catálogo de Affinity
    /// El campo 'id' puede venir como int, long o double desde el JSON de Affinity (ej: 19.0)
    /// </summary>
    public sealed class CiudadDto
    {
        [JsonPropertyName("id")]
        [JsonConverter(typeof(LongOrDoubleConverter))]
        public long Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("code")]
        public string? Code { get; set; }
    }

    /// <summary>
    /// DTO para deserializar la respuesta de géneros del catálogo de Affinity
    /// El campo 'id' puede venir como int, long o double desde el JSON de Affinity (ej: 1.0, 2.0)
    /// </summary>
    public sealed class GeneroDto
    {
        [JsonPropertyName("id")]
        [JsonConverter(typeof(LongOrDoubleConverter))]
        public long Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("code")]
        public string? Code { get; set; }
    }
}
