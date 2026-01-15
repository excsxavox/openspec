namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

/// <summary>
/// DTO para deserializar respuesta del catálogo completo desde gRPC
/// </summary>
public class CatalogoCompletoDto
{
    public CatalogoDto? Catalogo { get; set; }
    public List<CatalogoDetalleDto>? Detalles { get; set; }
    public int TotalDetalles { get; set; }
}

/// <summary>
/// DTO para el catálogo (antes CatalogoMaestroDto)
/// </summary>
public class CatalogoDto
{
    public Guid IdCatalogos { get; set; }
    public Guid? IdCompania { get; set; }  // Nullable to match Catalogos API (global catalogs have null IdCompania)
    public string Codigo { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaModificacion { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public string UsuarioCreacion { get; set; } = string.Empty;
    public string UsuarioModificacion { get; set; } = string.Empty;
    public string? UsuarioEliminacion { get; set; }
}

/// <summary>
/// DTO para el detalle del catálogo
/// </summary>
public class CatalogoDetalleDto
{
    public Guid IdCatalogoDetalles { get; set; }
    public Guid IdCatalogos { get; set; }
    public Guid? IdCatalogoDetallePadre { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaModificacion { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public string UsuarioCreacion { get; set; } = string.Empty;
    public string UsuarioModificacion { get; set; } = string.Empty;
    public string? UsuarioEliminacion { get; set; }
    public string? CodigoCatalogo { get; set; }
}
