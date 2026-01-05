using System.Text.Json.Serialization;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// DTO para representar un catálogo completo con su maestro y detalles
/// </summary>
public class CatalogoCompletoDto
{
    [JsonPropertyName("maestro")]
    public CatalogoMaestroDto? Maestro { get; set; }
    
    [JsonPropertyName("detalles")]
    public List<CatalogoDetalleDto> Detalles { get; set; } = new();
    
    [JsonPropertyName("totalDetalles")]
    public int TotalDetalles { get; set; }
}







