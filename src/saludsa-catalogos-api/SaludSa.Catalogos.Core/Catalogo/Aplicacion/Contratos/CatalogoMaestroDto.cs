namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// DTO para Catálogo Maestro
/// </summary>
public record CatalogoMaestroDto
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
/// DTO para crear un Catálogo Maestro
/// </summary>
public record CrearCatalogoMaestroDto
{
    public Guid? IdEmpresa { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
    public int OrdenNivel { get; init; }
}

/// <summary>
/// DTO para actualizar un Catálogo Maestro
/// </summary>
public record ActualizarCatalogoMaestroDto
{
    public Guid IdCatalogoMaestro { get; init; }
    public string Valor { get; init; } = string.Empty;
    public int OrdenNivel { get; init; }
    public bool EstaActivo { get; init; }
}

