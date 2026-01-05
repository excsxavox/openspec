using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Clientes;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Servicios;

public class ServicioVentasRealizadas : IServicioVentasRealizadas
{
    private readonly IVentaRealizadaApiCliente _cliente;
    private readonly ILogger<ServicioVentasRealizadas> _logger;

    public ServicioVentasRealizadas(
        IVentaRealizadaApiCliente cliente,
        ILogger<ServicioVentasRealizadas> logger)
    {
        _cliente = cliente;
        _logger = logger;
    }

    public async Task<IEnumerable<VentaRealizada>> ObtenerAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Consultando ventas realizadas para usuario {UsuarioId}",
            usuarioId);

        var dtos = await _cliente.ObtenerAsync(usuarioId, cancellationToken);

        return dtos.Select(d => new VentaRealizada
        {
            VentaId = d.VentaId,
            UsuarioId = d.UsuarioId,
            Estado = d.Estado,
            FechaCreacion = d.FechaCreacion,
            FechaRealizacion = d.FechaRealizacion,
            Monto = d.Monto,
            Producto = d.Producto,
            Canal = d.Canal,
            NumeroOperacion = d.NumeroOperacion
        });
    }
}
