namespace SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Contratos;

/// <summary>
/// DTO para representar una zonificación de venta
/// </summary>
public record ZonificacionVentaDto(
    Guid IdZonificacionVenta,
    Guid IdLugar,
    Guid IdUsuario,
    bool Activo,
    DateTime? FechaCreacion,
    DateTime? FechaModificacion,
    Guid IdCompania);

/// <summary>
/// Request para crear una zonificación de venta
/// </summary>
public record CrearZonificacionVentaRequest(
    Guid IdLugar,
    Guid IdUsuario);

/// <summary>
/// Response para crear una zonificación de venta
/// </summary>
public record CrearZonificacionVentaResponse(
    Guid IdZonificacionVenta,
    Guid IdLugar,
    Guid IdUsuario,
    bool Activo,
    DateTime? FechaCreacion,
    Guid IdCompania,
    string Mensaje);

/// <summary>
/// Request para actualizar una zonificación de venta
/// </summary>
public record ActualizarZonificacionVentaRequest(
    Guid? IdLugar = null,
    Guid? IdUsuario = null,
    bool? Activo = null);

/// <summary>
/// Response para actualizar una zonificación de venta
/// </summary>
public record ActualizarZonificacionVentaResponse(
    Guid IdZonificacionVenta,
    Guid IdLugar,
    Guid IdUsuario,
    bool Activo,
    DateTime FechaModificacion,
    string Mensaje);

/// <summary>
/// Request para consultar zonificaciones de venta
/// </summary>
public record ConsultarZonificacionVentaRequest(
    Guid? IdCompania = null,
    Guid? IdZonificacionVenta = null,
    Guid? IdUsuario = null,
    Guid? IdLugar = null,
    bool? Activo = null,
    DateTime? FechaCreacionDesde = null,
    DateTime? FechaCreacionHasta = null);

/// <summary>
/// Response para eliminar una zonificación de venta
/// </summary>
public record EliminarZonificacionVentaResponse(
    Guid IdZonificacionVenta,
    bool Eliminado,
    string Mensaje);
