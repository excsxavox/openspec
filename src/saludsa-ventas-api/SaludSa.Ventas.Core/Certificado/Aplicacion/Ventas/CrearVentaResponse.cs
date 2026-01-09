namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response para crear una venta
/// </summary>
public record CrearVentaResponse(
    int IdVentas,
    Guid IdCompania,
    DateTime FechaCreacion);
