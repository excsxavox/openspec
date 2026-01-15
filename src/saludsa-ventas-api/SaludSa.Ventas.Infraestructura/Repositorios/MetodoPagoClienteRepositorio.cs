using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

public class MetodoPagoClienteRepositorio : IMetodoPagoClienteRepositorio
{
    private readonly VentasDbContext _context;
    private readonly ILogger<MetodoPagoClienteRepositorio> _logger;

    public MetodoPagoClienteRepositorio(
        VentasDbContext context,
        ILogger<MetodoPagoClienteRepositorio> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IEnumerable<MetodoPagoCliente>> ConsultarTodosAsync(
        ConsultarMetodosPagoClienteFiltros filtros,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = _context.MetodosPagoClientes.AsNoTracking();

            // Aplicar filtros
            if (filtros.IdClientes.HasValue)
            {
                query = query.Where(mp => mp.IdClientes == filtros.IdClientes.Value);
            }

            if (!string.IsNullOrWhiteSpace(filtros.IdCatTipoMetodoPago))
            {
                query = query.Where(mp => mp.IdCatTipoMetodoPago == filtros.IdCatTipoMetodoPago);
            }

            if (filtros.Activo.HasValue)
            {
                query = query.Where(mp => mp.Activo == filtros.Activo.Value);
            }
            else
            {
                // Por defecto solo activos
                query = query.Where(mp => mp.Activo);
            }

            var metodosPago = await query
                .OrderByDescending(mp => mp.FechaCreacion)
                .ToListAsync(cancellationToken);

            return metodosPago;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar métodos de pago de cliente: {Mensaje}", mensaje);
            }
            throw;
        }
    }

    public async Task<MetodoPagoCliente?> ObtenerPorIdAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.MetodosPagoClientes
                .AsNoTracking()
                .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodosPago && mp.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar métodos de pago de cliente: {Mensaje}", mensaje);
            }
            throw;
        }
    }

    public async Task<MetodoPagoCliente?> ObtenerPorIdConTrackingAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.MetodosPagoClientes
                .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodosPago && mp.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener método de pago por ID con tracking: {Mensaje}", mensaje);
            }
            throw;
        }
    }

    public async Task<MetodoPagoCliente> AgregarAsync(
        MetodoPagoCliente metodoPago,
        CancellationToken cancellationToken)
    {
        try
        {
            _context.MetodosPagoClientes.Add(metodoPago);
            await _context.SaveChangesAsync(cancellationToken);

            return metodoPago;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al agregar método de pago: {Mensaje}", mensaje);
            }
            throw;
        }
    }

    public async Task<MetodoPagoCliente> ActualizarAsync(
        MetodoPagoCliente metodoPago,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return metodoPago;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar método de pago: {Mensaje}", mensaje);
            }
            throw;
        }
    }
}
