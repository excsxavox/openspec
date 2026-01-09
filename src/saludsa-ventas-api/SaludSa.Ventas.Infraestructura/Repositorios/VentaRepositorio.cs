using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.DbContext;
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
                .FirstOrDefaultAsync(v => v.IdVentas == ventaId, cancellationToken);

            if (venta == null)
            {
                _logger.LogWarning("Venta {VentaId} no encontrada en la base de datos", ventaId);
                return null;
            }

            return new VentaEstadoActual
            {
                VentaId = venta.IdVentas,
                EstadoActual = venta.IdCatEstado.ToString(), // IdCatEstado es Guid
                FechaCambio = venta.FechaModificacion ?? venta.FechaCreacion,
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
                .FirstOrDefaultAsync(v => v.IdVentas == ventaId, cancellationToken);

            if (venta == null)
            {
                _logger.LogWarning("No se encontró la venta {VentaId} para actualizar el estado", ventaId);
                return false;
            }

            // Convertir string a Guid para IdCatEstado
            if (Guid.TryParse(nuevoEstado, out var estadoGuid))
            {
                venta.IdCatEstado = estadoGuid;
            }
            // Si no es un Guid válido, mantener el estado actual o usar un valor por defecto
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