namespace SaludSa.Nexsa.Core.Aplicacion.Contratos;

/// <summary>
/// Filtros dinámicos para consultar transacciones (paginación vía query: pagina, tamanoPagina).
/// </summary>
public record ConsultarTransaccionesRequest(
    Guid? IdTransaccion = null,
    Guid? IdProducto = null,
    decimal? MontoMinimo = null,
    decimal? MontoMaximo = null,
    string? Estado = null,
    DateTime? FechaDesde = null,
    DateTime? FechaHasta = null,
    bool? SoloActivos = true
);

/// <summary>
/// DTO de transacción para listado y detalle.
/// </summary>
public record TransaccionDto(
    Guid IdTransaccion,
    Guid IdProducto,
    string? NombreProducto,
    decimal Monto,
    DateTime FechaTransaccion,
    string? Descripcion,
    string Estado,
    bool Activo,
    DateTime FechaCreacion,
    DateTime? FechaModificacion
);

/// <summary>
/// Solicitud para crear una transacción.
/// </summary>
public record CrearTransaccionSolicitud(
    Guid IdProducto,
    decimal Monto,
    DateTime FechaTransaccion,
    string? Descripcion,
    string? Estado
);

/// <summary>
/// Solicitud para actualizar una transacción.
/// </summary>
public record ActualizarTransaccionSolicitud(
    decimal Monto,
    DateTime FechaTransaccion,
    string? Descripcion,
    string Estado
);
