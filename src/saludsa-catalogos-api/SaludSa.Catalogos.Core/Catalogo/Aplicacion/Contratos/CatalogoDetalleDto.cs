using System.Text.Json.Serialization;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// DTO para Catálogo Detalle
/// </summary>
public class CatalogoDetalleDto
{
    [JsonPropertyName("idCatalogoDetalle")]
    public Guid IdCatalogoDetalle { get; set; }
    
    [JsonPropertyName("idCatalogoMaestro")]
    public Guid IdCatalogoMaestro { get; set; }
    
    [JsonPropertyName("idEmpresa")]
    public Guid? IdEmpresa { get; set; }
    
    [JsonPropertyName("nivel")]
    public int Nivel { get; set; }
    
    [JsonPropertyName("codigoDetalle")]
    public string CodigoDetalle { get; set; } = string.Empty;
    
    [JsonPropertyName("valor")]
    public string Valor { get; set; } = string.Empty;
    
    [JsonPropertyName("ordenNivel")]
    public int OrdenNivel { get; set; }
    
    [JsonPropertyName("ordenRelacion")]
    public int OrdenRelacion { get; set; }
    
    [JsonPropertyName("estaActivo")]
    public bool EstaActivo { get; set; }
    
    [JsonPropertyName("fechaCreacion")]
    public DateTime FechaCreacion { get; set; }
    
    [JsonPropertyName("fechaActualizacion")]
    public DateTime FechaActualizacion { get; set; }
    
    [JsonPropertyName("codigoMaestro")]
    public string? CodigoMaestro { get; set; }
}

/// <summary>
/// DTO para crear un Catálogo Detalle
/// </summary>
public record CrearCatalogoDetalleDto
{
    public Guid IdCatalogoMaestro { get; init; }
    public Guid? IdEmpresa { get; init; }
    public int Nivel { get; init; }
    public string CodigoDetalle { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
    public int OrdenNivel { get; init; }
    public int OrdenRelacion { get; init; }
}

/// <summary>
/// DTO para actualizar un Catálogo Detalle
/// </summary>
public record ActualizarCatalogoDetalleDto
{
    public Guid IdCatalogoDetalle { get; init; }
    public string Valor { get; init; } = string.Empty;
    public int OrdenNivel { get; init; }
    public int OrdenRelacion { get; init; }
    public bool EstaActivo { get; init; }
}

