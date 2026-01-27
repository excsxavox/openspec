namespace SaludSa.Compartido.Grpc.Contratos;

/// <summary>
/// Respuesta de precarga de catalogos
/// </summary>
public record PrecargaCatalogosRespuesta(
    bool Exito,
    string Mensaje,
    int CatalogosActualizados,
    List<string> Catalogos,
    DateTime FechaPrecarga
);

/// <summary>
/// Respuesta de catalogo generico
/// </summary>
public record CatalogoRespuestaDto(
    bool Exito,
    string Mensaje,
    string DatosJson,
    int TotalRegistros
);

/// <summary>
/// Respuesta de catalogo tipado
/// </summary>
public record CatalogoRespuestaDto<T>(
    bool Exito,
    string Mensaje,
    T? Datos,
    int TotalRegistros
);

#region DTOs para deserialización de respuestas gRPC de Catálogos

/// <summary>
/// DTO para deserializar respuesta del catálogo completo desde gRPC.
/// NUEVA ESTRUCTURA: Usa Catalogo (no Maestro) + CatalogoDetalle
/// </summary>
public class CatalogoCompletoDto
{
    public CatalogoDto? Catalogo { get; set; }
    public List<CatalogoDetalleDto>? Detalles { get; set; }
    public int TotalDetalles { get; set; }
}

/// <summary>
/// DTO para el catálogo (antes Maestro)
/// NUEVA ESTRUCTURA: campos actualizados
/// </summary>
public class CatalogoDto
{
    public Guid IdCatalogos { get; set; }
    public Guid? IdCompania { get; set; }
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
/// NUEVA ESTRUCTURA: campos actualizados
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
    public string? CodigoAffinity { get; set; }
    public string? JsonAffinity { get; set; }
}

#endregion







