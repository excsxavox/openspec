using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

public class MetodoPagoRepositorio : IMetodoPagoRepositorio
{
    private readonly VentasDbContext _context;
    private readonly ILogger<MetodoPagoRepositorio> _logger;

    public MetodoPagoRepositorio(
        VentasDbContext context,
        ILogger<MetodoPagoRepositorio> logger)
    {
        _context = context;
        _logger = logger;
        _logger.LogInformation("MetodoPagoRepositorio inicializado - Usando base de datos REAL");
    }

    public async Task<IEnumerable<MetodoPago>> ObtenerPorVentaAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Consultando métodos de pago para venta {IdVentas} desde base de datos",
                idVentas);

            if (_context == null)
            {
                _logger.LogError("VentasDbContext es null");
                return Enumerable.Empty<MetodoPago>();
            }

            var metodosPago = await _context.MetodosPago
                .AsNoTracking()
                .Where(mp => mp.IdVentas == idVentas && mp.Activo)
                .OrderByDescending(mp => mp.FechaCreacion)
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Se encontraron {Cantidad} métodos de pago para venta {IdVentas}",
                metodosPago.Count,
                idVentas);

            return metodosPago;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al consultar métodos de pago para venta {IdVentas}: {Mensaje}",
                idVentas,
                ex.Message);
            throw;
        }
    }

    public async Task<MetodoPago?> ObtenerPorIdAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.MetodosPago
                .AsNoTracking()
                .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodosPago && mp.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener método de pago por ID: {Mensaje}", ex.Message);
            }
            throw;
        }
    }

    public async Task<MetodoPago?> ObtenerPorIdConTrackingAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.MetodosPago
                .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodosPago && mp.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener método de pago por ID con tracking: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<MetodoPago> AgregarAsync(
        MetodoPago metodoPago,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Agregando nuevo método de pago para venta {IdVentas} en base de datos",
                metodoPago.IdVentas);

            if (_context == null)
            {
                _logger.LogError("VentasDbContext es null");
                throw new InvalidOperationException("DbContext no está disponible");
            }

            // Agregar método de pago
            _context.MetodosPago.Add(metodoPago);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Método de pago {MetodoPagoId} agregado exitosamente",
                metodoPago.IdMetodosPago);

            return metodoPago;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al agregar método de pago: {Mensaje}",
                ex.Message);
            throw;
        }
    }

    public async Task<MetodoPago> ActualizarAsync(
        MetodoPago metodoPago,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La entidad ya debe estar siendo trackeada cuando llega aquí
            // Solo guardar cambios
            await _context.SaveChangesAsync(cancellationToken);
            return metodoPago;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar método de pago: {Mensaje}", ex.Message);
            throw;
        }
    }
}
