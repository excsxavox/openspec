using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

/// <summary>
/// DTO wrapper para la respuesta de Affinity que contiene el array de materiales
/// </summary>
public class MaterialCatalogoRespuestaDto
{
    [JsonPropertyName("data")]
    public List<MaterialCatalogoDto>? Data { get; set; }
}
