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

            var ventas = await _context.Ventas
                .AsNoTracking()
                .Where(v => v.IdUsuarioUnico == usuarioId 
                    && v.Activo 
                    && (v.Estado == 5 || v.Estado == 3)) // 5=Completada, 3=Aprobada
                .Include(v => v.PlanesVenta)
                .OrderByDescending(v => v.FechaCreacion)
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Se encontraron {Cantidad} ventas realizadas para usuario {UsuarioId}",
                ventas.Count,
                usuarioId);

            return ventas.Select(v => new
            {
                VentaId = v.Id,
                UsuarioId = v.IdUsuarioUnico,
                Estado = v.Estado.ToString(),
                FechaCreacion = v.FechaCreacion,
                FechaRealizacion = v.FechaModificacion ?? v.FechaCreacion,
                Producto = v.PlanesVenta.FirstOrDefault()?.FormaPago ?? "N/A",
                Canal = "WEB",
                NumeroOperacion = v.Id.ToString(),
                Monto = v.PlanesVenta.FirstOrDefault()?.Valor ?? 0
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
