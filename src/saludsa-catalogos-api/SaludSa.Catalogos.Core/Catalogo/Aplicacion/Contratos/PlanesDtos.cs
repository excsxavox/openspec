using System.ComponentModel.DataAnnotations;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// Request para obtener planes filtrados por sponsor y productos
/// </summary>
public record ObtenerPlanesRequest(
    [Required(ErrorMessage = "El identificador del sponsor es obligatorio")]
    [Range(1L, long.MaxValue, ErrorMessage = "El identificador del sponsor debe ser mayor a 0")]
    long idSponsor,
    
    [Required(ErrorMessage = "Debe proporcionar al menos un producto")]
    [MinLength(1, ErrorMessage = "Debe proporcionar al menos un producto")]
    List<long> idProductos,
    /// <summary>
    /// Si true (por defecto), solo planes con is_available_for_form. Si false, todos (activos e inactivos).
    /// Por defecto true para no romper clientes que no envían el campo (comportamiento ya desplegado).
    /// </summary>
    bool? SoloActivos = true
);

/// <summary>
/// Response con los planes disponibles (último nivel de jerarquía)
/// </summary>
public record ObtenerPlanesResponse(
    long idSponsor,
    string? NombreSponsor,
    List<PlanDto> Planes,
    int TotalPlanes,
    List<long> idProductosConsultados
);

/// <summary>
/// Información de un plan individual
/// </summary>
public record PlanDto(
    long Id,
    string Nombre,
    int Orden,
    long ProductoId,
    string? NombreProducto,
    long GrupoProductoId,
    string? NombreGrupoProducto,
    string? NombrePersonalizado,
    bool Disponible,
    decimal? PrecioBase,
    string? Descripcion,
    string? TipoCliente,
    Dictionary<string, object>? Metadata
);

/// <summary>
/// Resultado de la operación de obtener planes (uso interno del caso de uso)
/// </summary>
public record ObtenerPlanesResultado(
    bool Exitoso,
    ObtenerPlanesResponse? Data = null,
    string? MensajeError = null,
    List<string>? Errores = null
);
