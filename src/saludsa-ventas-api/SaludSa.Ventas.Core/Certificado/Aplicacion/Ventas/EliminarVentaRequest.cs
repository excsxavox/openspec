namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para eliminar (soft delete) una venta
/// </summary>
public record EliminarVentaRequest(
    Guid IdVentas);
