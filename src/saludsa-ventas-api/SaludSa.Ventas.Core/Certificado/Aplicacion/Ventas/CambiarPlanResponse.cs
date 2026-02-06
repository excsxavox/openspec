namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response para cambiar el plan de una venta
/// </summary>
public record CambiarPlanResponse(
    // Datos de la nueva venta creada
    CrearVentaConClienteResponse NuevaVenta,
    
    // ID de la venta cancelada
    Guid IdVentaCancelada,
    
    // Estado anterior de la venta cancelada
    string EstadoAnteriorVentaCancelada,
    
    // Mensaje descriptivo del resultado
    string Mensaje);
