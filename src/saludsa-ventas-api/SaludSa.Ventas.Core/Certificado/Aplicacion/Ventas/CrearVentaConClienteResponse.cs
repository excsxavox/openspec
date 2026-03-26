namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response para crear venta con cliente
/// </summary>
public record CrearVentaConClienteResponse(
    VentaDto? Venta,
    bool ClienteCreado,
    bool ClienteActualizado,
    Guid IdClienteContratante,
    Guid IdClienteTitular,
    Guid IdIntervinienteFacturacion,  // Renombrado de IdPersonaFacturacion
    List<string>? CamposFaltantesParaVenta,
    string Mensaje);
