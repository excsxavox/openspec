using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.DbContext;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

public class VentasPendientesRepositorio : IVentasPendientesRepositorio
{
    private readonly VentasDbContext _context;
    private readonly ILogger<VentasPendientesRepositorio> _logger;

    public VentasPendientesRepositorio(
        VentasDbContext context,
        ILogger<VentasPendientesRepositorio> logger)
    {
        _context = context;
        _logger = logger;
        _logger.LogInformation("VentasPendientesRepositorio inicializado - Usando base de datos REAL");
    }

    public async Task<IReadOnlyCollection<VentaPendiente>> ObtenerPendientesAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Consultando ventas pendientes para usuario {UsuarioId} desde base de datos",
                usuarioId);

            if (_context == null)
            {
                _logger.LogError("VentasDbContext es null");
                return Array.Empty<VentaPendiente>();
            }

            // TODO: Refactorizar este repositorio para usar la nueva estructura de Venta
            // La nueva estructura usa IdVendedor (Guid) en lugar de IdUsuarioUnico (int)
            // y IdCatEstado (Guid) en lugar de Estado (int)
            // Además, PlanesVenta ya no existe en la nueva estructura
            
            var ventas = await _context.Ventas
                .AsNoTracking()
                .Where(v => v.IdVendedor == new Guid(usuarioId.ToString().PadLeft(32, '0')) // Conversión temporal
                    && v.Activo)
                // TODO: Filtrar por estados usando IdCatEstado (Guid) en lugar de Estado (int)
                .OrderByDescending(v => v.FechaCreacion)
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Se encontraron {Cantidad} ventas pendientes para usuario {UsuarioId}",
                ventas.Count,
                usuarioId);

            return ventas.Select(v => new VentaPendiente
            {
                VentaId = v.IdVentas, // Ya es Guid ahora
                UsuarioId = usuarioId, // Mantener el usuarioId original del parámetro
                Estado = v.IdCatEstado.ToString(), // IdCatEstado es Guid
                FechaCreacion = v.FechaCreacion,
                Monto = v.Monto,
                Producto = "N/A", // TODO: Obtener del catálogo usando IdProducto
                Canal = "WEB"
            }).ToList().AsReadOnly();
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al consultar ventas pendientes para usuario {UsuarioId}: {Mensaje}",
                usuarioId,
                ex.Message);
            throw;
        }
    }

    public async Task<bool> ReabrirAsync(
        Guid ventaId,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Reabriendo venta {VentaId} para usuario {UsuarioId} en base de datos",
                ventaId,
                usuarioId);

            if (_context == null)
            {
                _logger.LogError("VentasDbContext es null");
                return false;
            }

            var venta = await _context.Ventas
                .FirstOrDefaultAsync(v => v.IdVentas == ventaId 
                    && v.IdVendedor == new Guid(usuarioId.ToString().PadLeft(32, '0')), cancellationToken);

            if (venta == null)
            {
                _logger.LogWarning(
                    "No se encontró la venta {VentaId} para el usuario {UsuarioId}",
                    ventaId,
                    usuarioId);
                return false;
            }

            // TODO: Actualizar IdCatEstado con el Guid correspondiente al estado "Pendiente"
            // venta.IdCatEstado = guidEstadoPendiente;
            venta.FechaModificacion = DateTime.UtcNow;
            venta.UsuarioModificacion = usuarioId.ToString();
            venta.Activo = true;

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Venta {VentaId} reabierta exitosamente",
                ventaId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al reabrir venta {VentaId}: {Mensaje}",
                ventaId,
                ex.Message);
            throw;
        }
    }
}
