using System.Text.Json.Serialization;

namespace SaludSa.Compartido.Aplicacion.DTOs;

/// <summary>
/// DTO para representar un catálogo completo con sus detalles
/// </summary>
public record CatalogoCompletoDto
{
    [JsonPropertyName("catalogo")]
    public CatalogoMaestroDto Maestro { get; init; } = null!;
    
    [JsonPropertyName("detalles")]
    public List<CatalogoDetalleDto> Detalles { get; init; } = new();
    
    [JsonPropertyName("totalDetalles")]
    public int TotalDetalles { get; init; }
}

/// <summary>
/// DTO para el catálogo maestro
/// </summary>
public record CatalogoMaestroDto
{
    [JsonPropertyName("idCatalogos")]
    public Guid IdCatalogos { get; init; }
    
    [JsonPropertyName("idCompania")]
    public Guid? IdCompania { get; init; }
    
    [JsonPropertyName("codigo")]
    public string Codigo { get; init; } = string.Empty;
    
    [JsonPropertyName("valor")]
    public string Valor { get; init; } = string.Empty;
    
    [JsonPropertyName("activo")]
    public bool Activo { get; init; }
    
    [JsonPropertyName("fechaCreacion")]
    public DateTime FechaCreacion { get; init; }
    
    [JsonPropertyName("fechaModificacion")]
    public DateTime FechaModificacion { get; init; }
    
    [JsonPropertyName("fechaEliminacion")]
    public DateTime? FechaEliminacion { get; init; }
    
    [JsonPropertyName("usuarioCreacion")]
    public string UsuarioCreacion { get; init; } = string.Empty;
    
    [JsonPropertyName("usuarioModificacion")]
    public string UsuarioModificacion { get; init; } = string.Empty;
    
    [JsonPropertyName("usuarioEliminacion")]
    public string? UsuarioEliminacion { get; init; }
}

/// <summary>
/// DTO para crear un catálogo maestro
/// </summary>
public record CrearCatalogoMaestroDto
{
    [JsonPropertyName("idCompania")]
    public Guid? IdCompania { get; init; }
    
    [JsonPropertyName("codigo")]
    public string Codigo { get; init; } = string.Empty;
    
    [JsonPropertyName("valor")]
    public string Valor { get; init; } = string.Empty;
}

/// <summary>
/// DTO para actualizar un catálogo maestro
/// </summary>
public record ActualizarCatalogoMaestroDto
{
    [JsonPropertyName("idCatalogos")]
    public Guid IdCatalogos { get; init; }
    
    [JsonPropertyName("valor")]
    public string? Valor { get; init; }
    
    [JsonPropertyName("codigo")]
    public string? Codigo { get; init; }
    
    [JsonPropertyName("activo")]
    public bool? Activo { get; init; }
}

/// <summary>
/// DTO para el detalle del catálogo
/// </summary>
public record CatalogoDetalleDto
{
    [JsonPropertyName("idCatalogoDetalles")]
    public Guid IdCatalogoDetalles { get; init; }
    
    [JsonPropertyName("idCatalogos")]
    public Guid IdCatalogos { get; init; }
    
    [JsonPropertyName("idCatalogoDetallePadre")]
    public Guid? IdCatalogoDetallePadre { get; init; }
    
    [JsonPropertyName("codigo")]
    public string CodigoDetalle { get; init; } = string.Empty;
    
    [JsonPropertyName("valor")]
    public string Valor { get; init; } = string.Empty;
    
    [JsonPropertyName("orden")]
    public int OrdenNivel { get; init; }
    
    [JsonPropertyName("activo")]
    public bool EstaActivo { get; init; }
    
    [JsonPropertyName("fechaCreacion")]
    public DateTime FechaCreacion { get; init; }
    
    [JsonPropertyName("fechaModificacion")]
    public DateTime FechaModificacion { get; init; }
    
    [JsonPropertyName("fechaEliminacion")]
    public DateTime? FechaEliminacion { get; init; }
    
    [JsonPropertyName("usuarioCreacion")]
    public string UsuarioCreacion { get; init; } = string.Empty;
    
    [JsonPropertyName("usuarioModificacion")]
    public string UsuarioModificacion { get; init; } = string.Empty;
    
    [JsonPropertyName("usuarioEliminacion")]
    public string? UsuarioEliminacion { get; init; }
    
    [JsonPropertyName("codigoCatalogo")]
    public string? CodigoCatalogo { get; init; }
}
