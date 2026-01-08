namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

// CatalogoDetalleDto ahora está en SaludSa.Compartido.Grpc.Contratos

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

