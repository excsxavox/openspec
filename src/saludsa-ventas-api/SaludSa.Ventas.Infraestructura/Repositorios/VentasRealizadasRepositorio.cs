using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Clientes;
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

    public async Task<IEnumerable<VentaRealizadaApiDto>> ObtenerRealizadasAsync(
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
                return Enumerable.Empty<VentaRealizadaApiDto>();
            }

            var ventas = await _context.Ventas
                .AsNoTracking()
                .Where(v => v.UsuarioId == usuarioId 
                    && v.Activo 
                    && (v.Estado == "REALIZADA" || v.Estado == "COMPLETADA" || v.Estado == "FINALIZADA"))
                .Include(v => v.PlanVenta)
                .OrderByDescending(v => v.Fecha)
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Se encontraron {Cantidad} ventas realizadas para usuario {UsuarioId}",
                ventas.Count,
                usuarioId);

            return ventas.Select(v => new VentaRealizadaApiDto
            {
                VentaId = v.Id,
                UsuarioId = v.UsuarioId,
                Estado = v.Estado,
                FechaCreacion = v.Fecha,
                FechaRealizacion = v.FechaModificacion ?? v.Fecha,
                Producto = v.PlanVenta?.Nombre ?? "N/A",
                Canal = "WEB", // TODO: Agregar campo Canal a la entidad Venta si es necesario
                NumeroOperacion = v.Id.ToString(),
                Monto = v.Monto
            });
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
