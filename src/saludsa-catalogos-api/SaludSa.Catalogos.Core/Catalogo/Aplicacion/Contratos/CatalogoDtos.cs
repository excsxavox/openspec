namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// DTO para Catálogo
/// </summary>
public record CatalogoDto
{
    public Guid IdCatalogos { get; init; }
    public Guid? IdCompania { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
    public bool Activo { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime FechaModificacion { get; init; }
    public DateTime? FechaEliminacion { get; init; }
    public string UsuarioCreacion { get; init; } = string.Empty;
    public string UsuarioModificacion { get; init; } = string.Empty;
    public string? UsuarioEliminacion { get; init; }
}

/// <summary>
/// DTO para crear un Catálogo
/// </summary>
public record CrearCatalogoDto
{
    public Guid? IdCompania { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
}

/// <summary>
/// DTO para actualizar un Catálogo
/// </summary>
public record ActualizarCatalogoDto
{
    public Guid IdCatalogos { get; init; }
    public string? Valor { get; init; }
    public string? Codigo { get; init; }
    public bool? Activo { get; init; }
}

/// <summary>
/// Respuesta para la obtención de todos los catálogos
/// </summary>
public class ObtenerTodosCatalogosResultado
{
    public bool Exitoso { get; set; }
    public List<CatalogoDto>? Catalogos { get; set; }
    public string? CodigoError { get; set; }
    public string? MensajeError { get; set; }
    public int CodigoHttp { get; set; }
}

/// <summary>
/// Datos de precarga de catálogos (para usar dentro de RespuestaApi)
/// </summary>
public record PrecargarCatalogosDto(
    int CatalogosActualizados,
    List<string> Catalogos,
    DateTime FechaPrecarga
);


