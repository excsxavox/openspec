using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Clientes;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public class VentasPendientesApiCliente : IVentasPendientesApiCliente
{
    public Task<IReadOnlyCollection<VentaPendiente>> ObtenerPendientesAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var mock = new List<VentaPendiente>
        {
            new()
            {
                VentaId = 101,
                UsuarioId = usuarioId,
                Estado = "PENDIENTE",
                FechaCreacion = DateTime.UtcNow.AddDays(-2),
                Monto = 150.75m,
                Producto = "Seguro de Salud",
                Canal = "WEB"
            },
            new()
            {
                VentaId = 102,
                UsuarioId = usuarioId,
                Estado = "PENDIENTE",
                FechaCreacion = DateTime.UtcNow.AddDays(-1),
                Monto = 89.99m,
                Producto = "Seguro Vehicular",
                Canal = "APP"
            }
        };

        return Task.FromResult<IReadOnlyCollection<VentaPendiente>>(mock);
    }

    public Task<bool> ReabrirAsync(
        int ventaId,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        // mock de éxito
        return Task.FromResult(true);
    }
}
