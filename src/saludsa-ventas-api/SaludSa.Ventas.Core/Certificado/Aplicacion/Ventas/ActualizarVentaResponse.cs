namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response para actualizar una venta
/// </summary>
public record ActualizarVentaResponse(
    Guid IdVentas,
    DateTime FechaModificacion);
