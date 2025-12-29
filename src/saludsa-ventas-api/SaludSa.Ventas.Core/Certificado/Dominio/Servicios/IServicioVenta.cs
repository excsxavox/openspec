namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

public interface IServicioVenta
{
    Task<VentaEstadoActual?> ObtenerEstadoActualAsync(
        int ventaId,
        CancellationToken cancellationToken);

    Task<bool> ActualizarEstadoAsync(
        int ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        CancellationToken cancellationToken);
}

public class VentaEstadoActual
{
    public int VentaId { get; set; }
    public string EstadoActual { get; set; } = default!;
    public DateTime FechaCambio { get; set; }
    public string? EstadoAnterior { get; set; }
}
