namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

public record ReabrirVentaPendienteResponse
{
    public int VentaId { get; set; }
    public bool Reabierta {  get; set; } = false;
}