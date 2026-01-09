using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

public interface IVentaRepositorio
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