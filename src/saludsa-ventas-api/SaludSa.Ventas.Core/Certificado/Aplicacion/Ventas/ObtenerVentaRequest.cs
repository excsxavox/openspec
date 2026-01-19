namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para obtener una venta por ID
/// </summary>
public record ObtenerVentaRequest(
    Guid IdVentas);
