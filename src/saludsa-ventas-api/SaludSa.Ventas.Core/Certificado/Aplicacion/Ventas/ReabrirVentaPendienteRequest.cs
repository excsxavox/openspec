namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

public record ReabrirVentaPendienteRequest {
    public Guid VentaId { get; init; }
    public int UsuarioId { get; init; }
}