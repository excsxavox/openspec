using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Clientes;

public class VentasApiCliente : IVentasApiCliente
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILogger<VentasApiCliente> _logger;

    public VentasApiCliente(
        IVentaRepositorio repositorio,
        ILogger<VentasApiCliente> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    public Task<VentaEstadoActual?> ObtenerEstadoVentaAsync(
        Guid ventaId,
        CancellationToken cancellationToken)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Obteniendo estado de venta {VentaId} desde repositorio",
                ventaId);
        }

        return _repositorio.ObtenerEstadoActualAsync(ventaId, cancellationToken);
    }

    public Task<bool> ActualizarEstadoVentaAsync(
        Guid ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        CancellationToken cancellationToken)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Actualizando estado de venta {VentaId} a {NuevoEstado} desde repositorio",
                ventaId,
                nuevoEstado);
        }

        return _repositorio.ActualizarEstadoAsync(
            ventaId,
            nuevoEstado,
            usuarioId,
            observacion,
            cancellationToken);
    }
}