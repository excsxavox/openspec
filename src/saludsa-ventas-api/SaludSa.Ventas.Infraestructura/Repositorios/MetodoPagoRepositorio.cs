using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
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
    private const string ClaveLogMensaje = "Mensaje";
    
    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;

    public MetodoPagoRepositorio(
        VentasDbContext context,
        ILoggerPort loggerEventGrid)
    {
        _context = context;
        _loggerEventGrid = loggerEventGrid;
    }

    public async Task<IEnumerable<MetodoPago>> ObtenerPorVentaAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        try
        {
            if (_context == null)
            {
                throw new InvalidOperationException("DbContext no está disponible");
            }

            // TEMPORAL: Tabla Ventas.MetodosPago fue eliminada
            // var metodosPago = await _context.MetodosPago
            //     .AsNoTracking()
            //     .Where(mp => mp.IdVentas == idVentas && mp.Activo)
            //     .OrderByDescending(mp => mp.FechaCreacion)
            //     .ToListAsync(cancellationToken);
            // TODO: Refactorizar para usar Clientes.MetodosPago
            var metodosPago = new List<MetodoPago>(); // Lista vacía temporal

            return metodosPago;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar métodos de pago para venta",
                ex,
                new Dictionary<string, string>
                {
                    { "IdVentas", idVentas.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<MetodoPago?> ObtenerPorIdAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // TEMPORAL: Tabla Ventas.MetodosPago fue eliminada
            // return await _context.MetodosPago
            //     .AsNoTracking()
            //     .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodosPago && mp.Activo, cancellationToken);
            // TODO: Refactorizar para usar Clientes.MetodosPago
            return null; // Temporalmente null
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener método de pago por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<MetodoPago?> ObtenerPorIdConTrackingAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // TEMPORAL: Tabla Ventas.MetodosPago fue eliminada
            // return await _context.MetodosPago
            //     .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodosPago && mp.Activo, cancellationToken);
            // TODO: Refactorizar para usar Clientes.MetodosPago
            return null; // Temporalmente null
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener método de pago por ID con tracking",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<MetodoPago> AgregarAsync(
        MetodoPago metodoPago,
        CancellationToken cancellationToken)
    {
        try
        {
            if (_context == null)
            {
                throw new InvalidOperationException("DbContext no está disponible");
            }

            // TEMPORAL: Tabla Ventas.MetodosPago fue eliminada
            // Agregar método de pago
            // _context.MetodosPago.Add(metodoPago);
            // await _context.SaveChangesAsync(cancellationToken);
            // TODO: Refactorizar para usar Clientes.MetodosPago
            throw new InvalidOperationException("No se puede agregar método de pago. Tabla Ventas.MetodosPago fue eliminada, usar Clientes.MetodosPago");

            return metodoPago;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al agregar método de pago",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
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
            _loggerEventGrid.Error(
                "Error al actualizar método de pago",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }
}
