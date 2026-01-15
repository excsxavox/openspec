using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

public class VentasRealizadasRepositorio : IVentasRealizadasRepositorio
{
    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;

    public VentasRealizadasRepositorio(
        VentasDbContext context,
        ILoggerPort loggerEventGrid)
    {
        _context = context;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<IEnumerable<object>> ObtenerRealizadasAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        try
        {
            if (_context == null)
            {
                return Enumerable.Empty<object>();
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

            return ventas.Select(v => new
            {
                VentaId = v.IdVentas, // Ya es Guid ahora
                UsuarioId = v.IdVendedor.ToString(),
                Estado = v.IdCatEstado,
                FechaCreacion = v.FechaCreacion,
                FechaRealizacion = v.FechaModificacion ?? v.FechaCreacion,
                Producto = "N/A", // TODO: Obtener del catálogo usando IdProducto
                Canal = "WEB",
                NumeroOperacion = v.IdVentas.ToString(),
                Monto = v.Monto
            }).Cast<object>();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar ventas realizadas para usuario",
                ex,
                new Dictionary<string, string>
                {
                    { "UsuarioId", usuarioId.ToString() },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }
}
