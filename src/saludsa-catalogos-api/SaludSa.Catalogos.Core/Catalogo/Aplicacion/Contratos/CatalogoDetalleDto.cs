namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// DTO para Catálogo Detalle
/// </summary>
public record CatalogoDetalleDto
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

