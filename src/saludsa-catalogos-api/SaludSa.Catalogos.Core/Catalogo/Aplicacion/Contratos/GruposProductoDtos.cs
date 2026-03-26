using System.ComponentModel.DataAnnotations;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

/// <summary>
/// Request para obtener grupos de productos filtrados por sponsor y tipo de cliente
/// </summary>
public record ObtenerGruposProductoRequest(
    [Required(ErrorMessage = "El identificador del sponsor es obligatorio")]
    [Range(1, long.MaxValue, ErrorMessage = "El identificador del sponsor debe ser mayor a 0")]
    long idSponsor,
    /// <summary>
    /// Tipo de cliente para filtrar: NATURAL, JURIDICO o null para todos
    /// </summary>
    string? tipoCliente = null,
    /// <summary>
    /// Si true (por defecto), solo grupos/planes con is_available_for_form. Si false, todos (activos e inactivos).
    /// Por defecto true para no romper clientes que no envían el campo (comportamiento ya desplegado).
    /// </summary>
    bool? SoloActivos = true
);

/// <summary>
/// Response con los grupos de productos disponibles
/// </summary>
public record ObtenerGruposProductoResponse(
    long idSponsor,
    string? NombreSponsor,
    List<GrupoProductoDto> Grupos,
    int TotalGrupos
);

/// <summary>
/// Información de un grupo de producto
/// </summary>
public record GrupoProductoDto(
    long Id,
    string? Codigo,
    string Nombre,
    string? Descripcion,
    int Orden,
    bool Activo,
    string? TipoCliente,
    int CantidadProductos,
    Dictionary<string, object>? Metadata
);

/// <summary>
/// Resultado de la operación de obtener grupos de productos
/// </summary>
public record ObtenerGruposProductoResultado(
    bool Exitoso,
    ObtenerGruposProductoResponse? Data = null,
    string? MensajeError = null,
    List<string>? Errores = null
);

