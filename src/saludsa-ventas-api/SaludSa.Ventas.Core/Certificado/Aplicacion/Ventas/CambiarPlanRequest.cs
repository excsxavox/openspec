namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para cambiar el plan de una venta
/// Cancela la venta actual y crea una nueva venta con los datos proporcionados
/// </summary>
public record CambiarPlanRequest(
    // ID de la venta actual que se cancelará
    Guid IdVentaActual,
    
    // Datos para crear la nueva venta (reutiliza el mismo request de CrearVentaConClienteRequest)
    CrearVentaConClienteRequest DatosNuevaVenta);
