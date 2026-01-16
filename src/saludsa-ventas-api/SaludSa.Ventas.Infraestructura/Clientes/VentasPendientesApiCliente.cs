using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Clientes;

public class VentasPendientesApiCliente : IVentasPendientesApiCliente
{
    private readonly IVentasPendientesRepositorio _repositorio;
    private readonly ILogger<VentasPendientesApiCliente> _logger;

    public VentasPendientesApiCliente(
        IVentasPendientesRepositorio repositorio,
        ILogger<VentasPendientesApiCliente> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    public Task<IReadOnlyCollection<VentaPendiente>> ObtenerPendientesAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Obteniendo ventas pendientes para usuario {UsuarioId} desde repositorio",
                usuarioId);
        }

        return _repositorio.ObtenerPendientesAsync(usuarioId, cancellationToken);
    }

    public Task<bool> ReabrirAsync(
        Guid ventaId,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Reabriendo venta {VentaId} para usuario {UsuarioId} desde repositorio",
                ventaId,
                usuarioId);
        }

        return _repositorio.ReabrirAsync(ventaId, usuarioId, cancellationToken);
    }
}
