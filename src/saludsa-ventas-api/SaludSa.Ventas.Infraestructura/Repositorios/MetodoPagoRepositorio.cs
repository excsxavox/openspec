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

    public async Task<IEnumerable<MetodoPago>> ObtenerPorClienteAsync(
        int clienteId,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Consultando métodos de pago para cliente {ClienteId} desde base de datos",
                clienteId);

            if (_context == null)
            {
                _logger.LogError("VentasDbContext es null");
                return Enumerable.Empty<MetodoPago>();
            }

            var metodosPago = await _context.MetodosPago
                .AsNoTracking()
                .Where(mp => mp.IdClienteTipo == clienteId && mp.Activo)
                .Include(mp => mp.TarjetaCredito)
                .Include(mp => mp.TransferenciaBancaria)
                .OrderByDescending(mp => mp.FechaCreacion)
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Se encontraron {Cantidad} métodos de pago para cliente {ClienteId}",
                metodosPago.Count,
                clienteId);

            return metodosPago;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al consultar métodos de pago para cliente {ClienteId}: {Mensaje}",
                clienteId,
                ex.Message);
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
                "Agregando nuevo método de pago tipo {Tipo} para cliente {ClienteId} en base de datos",
                metodoPago.Tipo,
                metodoPago.IdClienteTipo);

            if (_context == null)
            {
                _logger.LogError("VentasDbContext es null");
                throw new InvalidOperationException("DbContext no está disponible");
            }

            // Agregar método de pago
            _context.MetodosPago.Add(metodoPago);
            
            // Guardar primero para obtener el ID generado
            await _context.SaveChangesAsync(cancellationToken);

            // Si tiene tarjeta de crédito, agregarla con el ID del método de pago
            if (metodoPago.TarjetaCredito != null)
            {
                metodoPago.TarjetaCredito.IdMetodoPagos = metodoPago.Id;
                _context.TarjetasCreditos.Add(metodoPago.TarjetaCredito);
            }

            // Si tiene transferencia bancaria, agregarla con el ID del método de pago
            if (metodoPago.TransferenciaBancaria != null)
            {
                metodoPago.TransferenciaBancaria.IdMetodoPagos = metodoPago.Id;
                _context.TransferenciasBancarias.Add(metodoPago.TransferenciaBancaria);
            }

            // Guardar las entidades relacionadas
            if (metodoPago.TarjetaCredito != null || metodoPago.TransferenciaBancaria != null)
            {
                await _context.SaveChangesAsync(cancellationToken);
            }

            _logger.LogInformation(
                "Método de pago {MetodoPagoId} agregado exitosamente",
                metodoPago.Id);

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
}
