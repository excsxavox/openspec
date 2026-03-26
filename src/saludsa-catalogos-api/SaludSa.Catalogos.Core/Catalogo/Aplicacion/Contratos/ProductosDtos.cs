using System.ComponentModel.DataAnnotations;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// Request para obtener productos filtrados por sponsor y grupos de productos
/// </summary>
public record ObtenerProductosRequest(
    [Required(ErrorMessage = "El identificador del sponsor es obligatorio")]
    [Range(1L, long.MaxValue, ErrorMessage = "El identificador del sponsor debe ser mayor a 0")]
    long idSponsor,
    
    [Required(ErrorMessage = "Debe proporcionar al menos un grupo de productos")]
    [MinLength(1, ErrorMessage = "Debe proporcionar al menos un grupo de productos")]
    List<long> idGruposProducto,
    /// <summary>
    /// Si true (por defecto), solo productos/planes con is_available_for_form. Si false, todos (activos e inactivos).
    /// Por defecto true para no romper clientes que no envían el campo (comportamiento ya desplegado).
    /// </summary>
    bool? SoloActivos = true
);

/// <summary>
/// Response con los productos disponibles (último nivel de jerarquía)
/// </summary>
public record ObtenerProductosResponse(
    long idSponsor,
    string? NombreSponsor,
    List<ProductoDto> Productos,
    int TotalProductos,
    List<long> idGruposConsultados
);

/// <summary>
/// Información de un producto individual
/// </summary>
public record ProductoDto(
    long Id,
    string Nombre,
    int Orden,
    long GrupoProductoId,
    string? NombreGrupo,
    string? NombrePersonalizado,
    bool Disponible,
    Dictionary<string, object>? Metadata
);

/// <summary>
/// Resultado de la operación de obtener productos (uso interno del caso de uso)
/// </summary>
public record ObtenerProductosResultado(
    bool Exitoso,
    ObtenerProductosResponse? Data = null,
    string? MensajeError = null,
    List<string>? Errores = null
);
