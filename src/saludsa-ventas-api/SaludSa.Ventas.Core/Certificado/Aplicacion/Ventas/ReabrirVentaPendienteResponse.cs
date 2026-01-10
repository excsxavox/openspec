namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

public record ReabrirVentaPendienteResponse
{
    public Guid VentaId { get; set; }
    public bool Reabierta {  get; set; } = false;
}