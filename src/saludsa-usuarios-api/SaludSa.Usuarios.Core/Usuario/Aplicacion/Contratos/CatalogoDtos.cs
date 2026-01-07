namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

/// <summary>
/// DTO para deserializar respuesta del catálogo completo desde gRPC
/// </summary>
public class CatalogoCompletoDto
{
    public CatalogoMaestroDto? Maestro { get; set; }
    public List<CatalogoDetalleDto>? Detalles { get; set; }
    public int TotalDetalles { get; set; }
}

/// <summary>
/// DTO para el maestro del catálogo
/// </summary>
public class CatalogoMaestroDto
{
    public Guid IdCatalogoMaestro { get; set; }
    public Guid? IdEmpresa { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
}

/// <summary>
/// DTO para el detalle del catálogo
/// </summary>
public class CatalogoDetalleDto
{
    public Guid IdCatalogoDetalle { get; set; }
    public Guid IdCatalogoMaestro { get; set; }
    public Guid? IdEmpresa { get; set; }
    public int Nivel { get; set; }
    public string CodigoDetalle { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public int OrdenNivel { get; set; }
    public int OrdenRelacion { get; set; }
    public bool EstaActivo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaActualizacion { get; set; }
    public string? CodigoMaestro { get; set; }
}
