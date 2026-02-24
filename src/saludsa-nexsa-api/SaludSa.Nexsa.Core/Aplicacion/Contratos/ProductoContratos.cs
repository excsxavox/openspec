namespace SaludSa.Nexsa.Core.Aplicacion.Contratos;

/// <summary>
/// Filtros dinámicos para consultar productos (paginación vía query: pagina, tamanoPagina).
/// </summary>
public record ConsultarProductosRequest(
    Guid? IdProducto = null,
    string? Nombre = null,
    string? Codigo = null,
    decimal? PrecioMinimo = null,
    decimal? PrecioMaximo = null,
    bool? SoloActivos = true
);

/// <summary>
/// DTO de producto para listado y detalle.
/// </summary>
public record ProductoDto(
    Guid IdProducto,
    string Nombre,
    string Codigo,
    string? Descripcion,
    decimal Precio,
    bool Activo,
    DateTime FechaCreacion,
    DateTime? FechaModificacion
);

/// <summary>
/// Solicitud para crear un producto.
/// </summary>
public record CrearProductoSolicitud(
    string Nombre,
    string Codigo,
    decimal Precio,
    string? Descripcion
);

/// <summary>
/// Solicitud para actualizar un producto.
/// </summary>
public record ActualizarProductoSolicitud(
    string Nombre,
    string Codigo,
    decimal Precio,
    string? Descripcion
);
