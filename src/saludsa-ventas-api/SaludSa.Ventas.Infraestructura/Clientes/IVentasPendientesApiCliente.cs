using System.Threading;
using System.Threading.Tasks;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

public interface IVentasPendientesApiCliente
{
    Task<IReadOnlyCollection<VentaPendiente>> ObtenerPendientesAsync(
        int usuarioId,
        CancellationToken cancellationToken);

    Task<bool> ReabrirAsync(
        int ventaId,
        int usuarioId,
        CancellationToken cancellationToken);
}
