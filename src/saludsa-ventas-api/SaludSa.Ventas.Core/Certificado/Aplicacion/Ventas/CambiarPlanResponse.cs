namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response para cambiar el plan de una venta.
/// </summary>
/// <param name="NuevaVenta">Datos de la nueva venta creada.</param>
/// <param name="IdVentaCancelada">ID de la venta origen del cambio de plan (nombre histórico; su estado no se modifica en este flujo).</param>
/// <param name="EstadoAnteriorVentaCancelada">Estado actual de la venta origen al momento del cambio de plan.</param>
/// <param name="Mensaje">Mensaje descriptivo del resultado.</param>
public record CambiarPlanResponse(
    CrearVentaConClienteResponse NuevaVenta,
    Guid IdVentaCancelada,
    string EstadoAnteriorVentaCancelada,
    string Mensaje);
