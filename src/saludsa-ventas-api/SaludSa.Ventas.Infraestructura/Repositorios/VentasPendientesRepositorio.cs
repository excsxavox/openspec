using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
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
    private readonly ILoggerPort _loggerEventGrid;

    public VentasPendientesRepositorio(
        VentasDbContext context,
        ILoggerPort loggerEventGrid)
    {
        _context = context;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<IReadOnlyCollection<VentaPendiente>> ObtenerPendientesAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        try
        {
            if (_context == null)
            {
                return Array.Empty<VentaPendiente>();
            }

            // Nota: Este repositorio usa la nueva estructura de Venta
            // La nueva estructura usa IdVendedor (Guid) en lugar de IdUsuarioUnico (int)
            // y IdCatEstado (string) en lugar de Estado (int)
            // Además, PlanesVenta ya no existe en la nueva estructura
            
            var ventas = await _context.Ventas
                .AsNoTracking()
                .Where(v => v.IdVendedor == new Guid(usuarioId.ToString().PadLeft(32, '0')) // Conversión temporal
                    && v.Activo)
                // Nota: El filtrado por estados se realiza usando IdCatEstado (string)
                .OrderByDescending(v => v.FechaCreacion)
                .ToListAsync(cancellationToken);

            return ventas.Select(v => new VentaPendiente
            {
                VentaId = v.IdVentas, // Ya es Guid ahora
                UsuarioId = usuarioId, // Mantener el usuarioId original del parámetro
                Estado = v.IdCatEstado, // IdCatEstado es string
                FechaCreacion = v.FechaCreacion,
                Monto = v.Monto
            }).ToList().AsReadOnly();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas pendientes para usuario",
                ex,
                new Dictionary<string, string>
                {
                    { "UsuarioId", usuarioId.ToString() },
                    { "Mensaje", ex.Message }
                });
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
            if (_context == null)
            {
                return false;
            }

            var venta = await _context.Ventas
                .FirstOrDefaultAsync(v => v.IdVentas == ventaId 
                    && v.IdVendedor == new Guid(usuarioId.ToString().PadLeft(32, '0')), cancellationToken);

            if (venta == null)
            {
                return false;
            }

            // Nota: IdCatEstado debe actualizarse con el Guid correspondiente al estado "Pendiente"
            // Esta actualización se realizará cuando se implemente el catálogo de estados
            // Reactivar la venta si estaba inactiva, o solo marcar modificación si ya está activa
            if (!venta.Activo)
            {
                venta.MarcarReactivacion(usuarioId.ToString());
            }
            else
            {
                venta.MarcarModificacion(usuarioId.ToString());
            }

            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al reabrir venta",
                ex,
                new Dictionary<string, string>
                {
                    { "VentaId", ventaId.ToString() },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }
}
