using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Clientes;

public interface IVentasApiCliente
{
    Task<VentaEstadoActual?> ObtenerEstadoVentaAsync(
        Guid ventaId,
        CancellationToken cancellationToken);

    Task<bool> ActualizarEstadoVentaAsync(
        Guid ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        long? idContratoAffinity = null,
        CancellationToken cancellationToken = default);
}
