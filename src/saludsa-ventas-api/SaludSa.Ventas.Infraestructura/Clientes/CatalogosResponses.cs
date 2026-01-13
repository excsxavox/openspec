namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Respuesta estándar del API que envuelve el resultado
/// </summary>
public record ResultadoResponse<T>
{
    public bool EsExitoso { get; init; }
    public T? Valor { get; init; }
    public string Error { get; init; } = string.Empty;
}

/// <summary>
/// Response combinado: Catalogo + Detalles
/// </summary>
public record CatalogoCompletoResponse
{
    public CatalogoResponse Catalogo { get; init; } = null!;
    public List<CatalogoDetalleResponse> Detalles { get; init; } = new();
    public int TotalDetalles { get; init; }
}

/// <summary>
/// Response del catálogo
/// </summary>
public record CatalogoResponse
{
    public Guid IdCatalogos { get; init; }
    public Guid? IdCompania { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
    public int Orden { get; init; }
    public bool Activo { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime FechaActualizacion { get; init; }
}

/// <summary>
/// Response del catálogo detalle
/// </summary>
public record CatalogoDetalleResponse
{
    public Guid IdCatalogoDetalles { get; init; }
    public Guid IdCatalogos { get; init; }
    public Guid? IdCompania { get; init; }
    public Guid? IdCatalogoDetallePadre { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
    public int Orden { get; init; }
    public bool Activo { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime FechaModificacion { get; init; }
    public string? CodigoCatalogo { get; init; }
}
