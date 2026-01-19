using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Clientes;

public class VentaRealizadaApiCliente : IVentaRealizadaApiCliente
{
    private readonly IVentasRealizadasRepositorio _repositorio;
    private readonly ILogger<VentaRealizadaApiCliente> _logger;

    public VentaRealizadaApiCliente(
        IVentasRealizadasRepositorio repositorio,
        ILogger<VentaRealizadaApiCliente> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    public async Task<IEnumerable<VentaRealizadaApiDto>> ObtenerAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Obteniendo ventas realizadas para usuario {UsuarioId} desde repositorio",
                usuarioId);
        }

        var resultados = await _repositorio.ObtenerRealizadasAsync(usuarioId, cancellationToken);
        
        // Mapear de object a VentaRealizadaApiDto usando reflexión o casting dinámico
        return resultados.Cast<dynamic>().Select(r => new VentaRealizadaApiDto
        {
            VentaId = r.VentaId,
            UsuarioId = r.UsuarioId,
            Estado = r.Estado,
            FechaCreacion = r.FechaCreacion,
            FechaRealizacion = r.FechaRealizacion,
            Producto = r.Producto,
            Canal = r.Canal,
            NumeroOperacion = r.NumeroOperacion,
            Monto = r.Monto
        });
    }
}
