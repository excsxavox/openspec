using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Clientes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

public class ServicioVenta : IServicioVenta
{
    private readonly IVentasApiCliente _ventasApiCliente;
    private readonly ILogger<ServicioVenta> _logger;

    public ServicioVenta(
        IVentasApiCliente ventasApiCliente,
        ILogger<ServicioVenta> logger)
    {
        _ventasApiCliente = ventasApiCliente;
        _logger = logger;
    }

    public async Task<VentaEstadoActual?> ObtenerEstadoActualAsync(
        Guid ventaId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Consultando estado actual de la venta {VentaId}",
            ventaId);

        // Convertir Guid a int para la API externa (si es necesario)
        // TODO: Actualizar la API externa para usar Guid
        return await _ventasApiCliente.ObtenerEstadoVentaAsync(
            ventaId,
            cancellationToken);
    }

    public async Task<bool> ActualizarEstadoAsync(
        Guid ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Actualizando estado de venta {VentaId} a {Estado} por usuario {UsuarioId}",
                ventaId, nuevoEstado, usuarioId);

            return await _ventasApiCliente.ActualizarEstadoVentaAsync(
                ventaId,
                nuevoEstado,
                usuarioId,
                observacion,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al actualizar estado de la venta {VentaId}",
                ventaId);

            return false;
        }
    }
}
