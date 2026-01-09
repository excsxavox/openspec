using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

public class VentaRepositorio : IVentaRepositorio
{
    private readonly VentasDbContext _context;
    private readonly ILogger<VentaRepositorio> _logger;

    public VentaRepositorio(
        VentasDbContext context,
        ILogger<VentaRepositorio> logger)
    {
        _context = context;
        _logger = logger;
        _logger.LogInformation("VentaRepositorio inicializado - Usando base de datos REAL");
    }

    public async Task<VentaEstadoActual?> ObtenerEstadoActualAsync(
        int ventaId,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Consultando estado actual de la venta {VentaId} desde base de datos",
                ventaId);

            if (_context == null)
            {
                _logger.LogError("VentasDbContext es null");
                return null;
            }

            var venta = await _context.Ventas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == ventaId, cancellationToken);

            if (venta == null)
            {
                _logger.LogWarning("Venta {VentaId} no encontrada en la base de datos", ventaId);
                return null;
            }

            return new VentaEstadoActual
            {
                VentaId = venta.Id,
                EstadoActual = venta.Estado ?? "PENDIENTE",
                FechaCambio = venta.FechaModificacion ?? venta.Fecha,
                EstadoAnterior = null
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al consultar estado de venta {VentaId}: {Mensaje}",
                ventaId,
                ex.Message);
            throw;
        }
    }

    public async Task<bool> ActualizarEstadoAsync(
        int ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Actualizando estado de venta {VentaId} a {NuevoEstado} por usuario {UsuarioId} en base de datos",
                ventaId, nuevoEstado, usuarioId);

            if (_context == null)
            {
                _logger.LogError("VentasDbContext es null");
                return false;
            }

            var venta = await _context.Ventas
                .FirstOrDefaultAsync(v => v.Id == ventaId, cancellationToken);

            if (venta == null)
            {
                _logger.LogWarning("No se encontró la venta {VentaId} para actualizar el estado", ventaId);
                return false;
            }

            venta.Estado = nuevoEstado;
            venta.FechaModificacion = DateTime.UtcNow;
            venta.UsuarioModificacion = usuarioId.ToString();

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Estado de venta {VentaId} actualizado exitosamente a {NuevoEstado}",
                ventaId, nuevoEstado);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al actualizar estado de venta {VentaId}: {Mensaje}",
                ventaId,
                ex.Message);
            throw;
        }
    }
}