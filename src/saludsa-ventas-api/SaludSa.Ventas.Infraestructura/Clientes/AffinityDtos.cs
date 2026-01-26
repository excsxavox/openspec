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

    /// <summary>
    /// DTO para deserializar la respuesta de tipos de cuenta del catálogo de Affinity
    /// El campo que debe usarse para Affinity es account_type_category_id (no account_type_id)
    /// </summary>
    public sealed class TipoCuentaDto
    {
        [JsonPropertyName("account_type_category_id")]
        [JsonConverter(typeof(LongOrDoubleConverter))]
        public long AccountTypeCategoryId { get; set; }

        [JsonPropertyName("account_type_category_name")]
        public string? AccountTypeCategoryName { get; set; }

        [JsonPropertyName("account_type_id")]
        [JsonConverter(typeof(LongOrDoubleConverter))]
        public long AccountTypeId { get; set; }

        [JsonPropertyName("account_type_name")]
        public string? AccountTypeName { get; set; }

        [JsonPropertyName("account_type_code")]
        public string? AccountTypeCode { get; set; }
    }
}
