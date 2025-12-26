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
/// Respuesta de catálogo completo (maestro + detalles)
/// </summary>
public record CatalogoCompletoResponse
{
    public CatalogoMaestroResponse Maestro { get; init; } = null!;
    public List<CatalogoDetalleResponse> Detalles { get; init; } = new();
    public int TotalDetalles { get; init; }
}

/// <summary>
/// Respuesta de catálogo maestro
/// </summary>
public record CatalogoMaestroResponse
{
    public Guid IdCatalogoMaestro { get; init; }
    public Guid? IdEmpresa { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
    public int OrdenNivel { get; init; }
    public bool EstaActivo { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime FechaActualizacion { get; init; }
}

/// <summary>
/// Respuesta de catálogo detalle
/// </summary>
public record CatalogoDetalleResponse
{
    public Guid IdCatalogoDetalle { get; init; }
    public Guid IdCatalogoMaestro { get; init; }
    public Guid? IdEmpresa { get; init; }
    public int Nivel { get; init; }
    public string CodigoDetalle { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
    public int OrdenNivel { get; init; }
    public int OrdenRelacion { get; init; }
    public bool EstaActivo { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime FechaActualizacion { get; init; }
    public string? CodigoMaestro { get; init; }
}

