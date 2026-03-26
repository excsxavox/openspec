namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response para eliminar una venta
/// </summary>
public record EliminarVentaResponse(
    Guid IdVentas,
    DateTime FechaEliminacion);
