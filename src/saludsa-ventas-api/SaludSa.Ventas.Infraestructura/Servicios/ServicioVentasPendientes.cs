using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Clientes;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Servicios;

public class ServicioVentasPendientes : IServicioVentasPendientes
{
    private readonly IVentasPendientesApiCliente _cliente;

    public ServicioVentasPendientes(IVentasPendientesApiCliente cliente)
    {
        _cliente = cliente;
    }

    public async Task<IReadOnlyCollection<VentaPendiente>> ObtenerPendientesAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var dtos = await _cliente.ObtenerPendientesAsync(usuarioId, cancellationToken);

        return dtos.Select(d => new VentaPendiente
        {
            VentaId = d.VentaId,
            UsuarioId = d.UsuarioId,
            Estado = d.Estado,
            FechaCreacion = d.FechaCreacion,
            Monto = d.Monto,
            Producto = d.Producto,
            Canal = d.Canal
        }).ToList();
    }

    public Task<bool> ReabrirAsync(
        Guid ventaId,
        int usuarioId,
        CancellationToken cancellationToken)
        => _cliente.ReabrirAsync(ventaId, usuarioId, cancellationToken);

    public Task<bool> ContinuarAsync(
        Guid ventaId,
        int usuarioId,
        CancellationToken cancellationToken)
        => Task.FromResult(true);
}
