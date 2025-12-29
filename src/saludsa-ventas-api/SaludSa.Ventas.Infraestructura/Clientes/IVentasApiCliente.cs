using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Clientes;

public interface IVentasApiCliente
{
    Task<VentaEstadoActual?> ObtenerEstadoVentaAsync(
        int ventaId,
        CancellationToken cancellationToken);

    Task<bool> ActualizarEstadoVentaAsync(
        int ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        CancellationToken cancellationToken);
}
