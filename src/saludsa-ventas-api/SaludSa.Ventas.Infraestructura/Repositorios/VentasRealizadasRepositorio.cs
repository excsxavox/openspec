using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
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
    private readonly ILogger<VentasRealizadasRepositorio> _logger;

    public VentasRealizadasRepositorio(
        VentasDbContext context,
        ILogger<VentasRealizadasRepositorio> logger)
    {
        _context = context;
        _logger = logger;
        _logger.LogInformation("VentasRealizadasRepositorio inicializado - Usando base de datos REAL");
    }

    public async Task<IEnumerable<object>> ObtenerRealizadasAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Consultando ventas realizadas para usuario {UsuarioId} desde base de datos",
                usuarioId);

            if (_context == null)
            {
                _logger.LogError("VentasDbContext es null");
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

            _logger.LogInformation(
                "Se encontraron {Cantidad} ventas realizadas para usuario {UsuarioId}",
                ventas.Count,
                usuarioId);

            return ventas.Select(v => new
            {
                VentaId = v.IdVentas, // Ya es Guid ahora
                UsuarioId = v.IdVendedor.ToString(),
                Estado = v.IdCatEstado.ToString(),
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
            _logger.LogError(
                ex,
                "Error al consultar ventas realizadas para usuario {UsuarioId}: {Mensaje}",
                usuarioId,
                ex.Message);
            throw;
        }
    }
}
