namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para renovar una venta (crear una copia con IdVentasPadre)
/// </summary>
public record RenovarVentaRequest(
    Guid IdVentasPadre,  // ID de la venta original que se va a renovar
    Guid? IdCompania = null);  // Opcional, si no viene se obtiene del token
