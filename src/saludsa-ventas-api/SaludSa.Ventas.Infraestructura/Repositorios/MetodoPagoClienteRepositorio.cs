using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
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
    private const string ClaveLogMensaje = "Mensaje";
    
    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;

    public MetodoPagoClienteRepositorio(
        VentasDbContext context,
        ILoggerPort loggerEventGrid)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            _loggerEventGrid.Error(
                "Error al consultar métodos de pago de cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, string>> ObtenerIdCatTipoMetodoPagoPorIdsAsync(
        IEnumerable<Guid> idsMetodosPago,
        CancellationToken cancellationToken = default)
    {
        if (idsMetodosPago == null)
        {
            return new Dictionary<Guid, string>();
        }

        var idsLista = idsMetodosPago.Distinct().ToList();
        if (idsLista.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        try
        {
            var registros = await _context.MetodosPagoClientes
                .AsNoTracking()
                .Where(mp => idsLista.Contains(mp.IdMetodosPago) && mp.Activo && !string.IsNullOrWhiteSpace(mp.IdCatTipoMetodoPago))
                .Select(mp => new { mp.IdMetodosPago, mp.IdCatTipoMetodoPago })
                .ToListAsync(cancellationToken);

            return registros.ToDictionary(r => r.IdMetodosPago, r => r.IdCatTipoMetodoPago!);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener IdCatTipoMetodoPago por IDs",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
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
