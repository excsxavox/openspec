namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// DTO para Catálogo Detalle
/// </summary>
public record CatalogoDetalleDto
{
    public Guid IdCatalogoDetalles { get; init; }
    public Guid IdCatalogos { get; init; }
    public Guid? IdCatalogoDetallePadre { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
    public int Orden { get; init; }
    public bool Activo { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime FechaModificacion { get; init; }
    public DateTime? FechaEliminacion { get; init; }
    public string UsuarioCreacion { get; init; } = string.Empty;
    public string UsuarioModificacion { get; init; } = string.Empty;
    public string? UsuarioEliminacion { get; init; }
    public string? CodigoCatalogo { get; init; }
    public string? CodigoAffinity { get; init; }
    public string? JsonAffinity { get; init; }
}

/// <summary>
/// DTO para crear un Catálogo Detalle
/// </summary>
public record CrearCatalogoDetalleDto
{
    public Guid IdCatalogos { get; init; }
    public Guid? IdCatalogoDetallePadre { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
    public int Orden { get; init; }
}

/// <summary>
/// DTO para actualizar un Catálogo Detalle
/// </summary>
public record ActualizarCatalogoDetalleDto
{
    public Guid IdCatalogoDetalles { get; init; }
    public string? Valor { get; init; }
    public string? Codigo { get; init; }
    public int? Orden { get; init; }
    public Guid? IdCatalogoDetallePadre { get; init; }
    public bool? Activo { get; init; }
}

