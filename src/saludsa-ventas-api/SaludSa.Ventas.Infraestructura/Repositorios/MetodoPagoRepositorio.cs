using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Método de Pago
/// </summary>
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

            // Obtener la venta para acceder al ID del cliente asociado
            var venta = await _context.Ventas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.IdVentas == idVentas, cancellationToken);

            if (venta == null)
            {
                return new List<MetodoPago>();
            }

            // Obtener los métodos de pago del cliente contratante (quien generalmente paga)
            var metodosPagoCliente = await _context.MetodosPagoClientes
                .AsNoTracking()
                .Where(mp => mp.IdClientes == venta.IdClienteTipoContratante && mp.Activo)
                .OrderByDescending(mp => mp.FechaCreacion)
                .ToListAsync(cancellationToken);

            // Si no hay métodos de pago del contratante, intentar con el titular
            if (metodosPagoCliente.Count == 0 && venta.IdClienteTipoContratante != venta.IdClienteTipoTitular)
            {
                metodosPagoCliente = await _context.MetodosPagoClientes
                    .AsNoTracking()
                    .Where(mp => mp.IdClientes == venta.IdClienteTipoTitular && mp.Activo)
                    .OrderByDescending(mp => mp.FechaCreacion)
                    .ToListAsync(cancellationToken);
            }

            // Mapear MetodoPagoCliente a MetodoPago
            return metodosPagoCliente.Select(mp => MapearMetodoPagoClienteAMetodoPago(mp, idVentas));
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
            // Buscar el método de pago en Clientes.MetodosPago
            var metodoPagoCliente = await _context.MetodosPagoClientes
                .AsNoTracking()
                .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodosPago && mp.Activo, cancellationToken);

            if (metodoPagoCliente == null)
            {
                return null;
            }

            // Buscar una venta asociada al cliente para obtener el IdVentas
            // Usar la venta más reciente del cliente contratante o titular
            var venta = await _context.Ventas
                .AsNoTracking()
                .Where(v => (v.IdClienteTipoContratante == metodoPagoCliente.IdClientes ||
                            v.IdClienteTipoTitular == metodoPagoCliente.IdClientes) &&
                           v.Activo)
                .OrderByDescending(v => v.FechaCreacion)
                .FirstOrDefaultAsync(cancellationToken);

            if (venta == null)
            {
                // Si no hay venta asociada, no podemos mapear correctamente
                // Devolver null o lanzar excepción según el caso de uso
                return null;
            }

            return MapearMetodoPagoClienteAMetodoPago(metodoPagoCliente, venta.IdVentas);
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
            // Buscar el método de pago en Clientes.MetodosPago con tracking
            var metodoPagoCliente = await _context.MetodosPagoClientes
                .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodosPago && mp.Activo, cancellationToken);

            if (metodoPagoCliente == null)
            {
                return null;
            }

            // Buscar una venta asociada al cliente para obtener el IdVentas
            var venta = await _context.Ventas
                .AsNoTracking()
                .Where(v => (v.IdClienteTipoContratante == metodoPagoCliente.IdClientes ||
                            v.IdClienteTipoTitular == metodoPagoCliente.IdClientes) &&
                           v.Activo)
                .OrderByDescending(v => v.FechaCreacion)
                .FirstOrDefaultAsync(cancellationToken);

            if (venta == null)
            {
                return null;
            }

            // Crear un MetodoPago mapeado (nota: este objeto no será trackeado por EF,
            // pero el MetodoPagoCliente original sí lo está y será actualizado)
            var metodoPago = MapearMetodoPagoClienteAMetodoPago(metodoPagoCliente, venta.IdVentas);
            
            // Nota: Este método devuelve MetodoPago pero internamente trabajamos con MetodoPagoCliente.
            // El método ActualizarAsync deberá manejar la actualización del MetodoPagoCliente trackeado.
            return metodoPago;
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

            // Obtener la venta para acceder al ID del cliente asociado
            var venta = await _context.Ventas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.IdVentas == metodoPago.IdVentas, cancellationToken);

            if (venta == null)
            {
                throw new InvalidOperationException($"No se encontró la venta con ID {metodoPago.IdVentas}");
            }

            // Usar el cliente contratante (quien generalmente paga)
            var idCliente = venta.IdClienteTipoContratante;

            // Crear MetodoPagoCliente en lugar de MetodoPago
            var metodoPagoCliente = new MetodoPagoCliente
            {
                IdMetodosPago = metodoPago.IdMetodosPago,
                IdClientes = idCliente,
                IdCatTipoMetodoPago = metodoPago.IdCatTipoMetodoPago,
                InformacionMetodoPago = metodoPago.InformacionMetodoPago,
                Observaciones = metodoPago.Observaciones,
                Activo = metodoPago.Activo,
                FechaCreacion = metodoPago.FechaCreacion,
                FechaModificacion = metodoPago.FechaModificacion,
                FechaEliminacion = metodoPago.FechaEliminacion,
                UsuarioCreacion = metodoPago.UsuarioCreacion,
                UsuarioModificacion = metodoPago.UsuarioModificacion,
                UsuarioEliminacion = metodoPago.UsuarioEliminacion
            };

            await _context.MetodosPagoClientes.AddAsync(metodoPagoCliente, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            // Mapear de vuelta a MetodoPago para devolverlo
            return MapearMetodoPagoClienteAMetodoPago(metodoPagoCliente, metodoPago.IdVentas);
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
            // Buscar el MetodoPagoCliente correspondiente (debe estar trackeado si fue obtenido con ObtenerPorIdConTrackingAsync)
            var metodoPagoCliente = await _context.MetodosPagoClientes
                .FirstOrDefaultAsync(mp => mp.IdMetodosPago == metodoPago.IdMetodosPago, cancellationToken);

            if (metodoPagoCliente == null)
            {
                throw new InvalidOperationException($"No se encontró el método de pago con ID {metodoPago.IdMetodosPago} en Clientes.MetodosPago");
            }

            // Actualizar las propiedades del MetodoPagoCliente con los valores del MetodoPago
            metodoPagoCliente.IdCatTipoMetodoPago = metodoPago.IdCatTipoMetodoPago;
            metodoPagoCliente.InformacionMetodoPago = metodoPago.InformacionMetodoPago;
            metodoPagoCliente.Observaciones = metodoPago.Observaciones;
            metodoPagoCliente.Activo = metodoPago.Activo;
            metodoPagoCliente.FechaModificacion = metodoPago.FechaModificacion;
            metodoPagoCliente.FechaEliminacion = metodoPago.FechaEliminacion;
            metodoPagoCliente.UsuarioModificacion = metodoPago.UsuarioModificacion;
            metodoPagoCliente.UsuarioEliminacion = metodoPago.UsuarioEliminacion;

            // Guardar cambios
            await _context.SaveChangesAsync(cancellationToken);

            // Obtener IdVentas para mapear de vuelta a MetodoPago
            // Si el MetodoPago ya tiene IdVentas, usarlo; de lo contrario, buscar una venta asociada
            Guid idVentas = metodoPago.IdVentas;
            if (idVentas == Guid.Empty)
            {
                // Buscar una venta asociada al cliente
                var venta = await _context.Ventas
                    .AsNoTracking()
                    .Where(v => (v.IdClienteTipoContratante == metodoPagoCliente.IdClientes ||
                                v.IdClienteTipoTitular == metodoPagoCliente.IdClientes) &&
                               v.Activo)
                    .OrderByDescending(v => v.FechaCreacion)
                    .FirstOrDefaultAsync(cancellationToken);

                if (venta != null)
                {
                    idVentas = venta.IdVentas;
                }
            }

            // Mapear de vuelta a MetodoPago para devolverlo
            return MapearMetodoPagoClienteAMetodoPago(metodoPagoCliente, idVentas);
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

    /// <summary>
    /// Mapea un MetodoPagoCliente a MetodoPago asignando el IdVentas correspondiente
    /// Nota: Las propiedades de auditoría se establecen usando los métodos públicos de EntidadAuditable
    /// </summary>
    private static MetodoPago MapearMetodoPagoClienteAMetodoPago(MetodoPagoCliente metodoPagoCliente, Guid idVentas)
    {
        var metodoPago = new MetodoPago
        {
            IdMetodosPago = metodoPagoCliente.IdMetodosPago,
            IdVentas = idVentas,
            IdCatTipoMetodoPago = metodoPagoCliente.IdCatTipoMetodoPago,
            InformacionMetodoPago = metodoPagoCliente.InformacionMetodoPago,
            Observaciones = metodoPagoCliente.Observaciones
        };

        // Establecer propiedades de auditoría usando los métodos públicos
        var usuarioCreacion = metodoPagoCliente.UsuarioCreacion ?? "SISTEMA";
        
        // Primero establecer como creado (esto establece Activo=true, FechaCreacion, UsuarioCreacion)
        metodoPago.MarcarCreacion(usuarioCreacion);
        
        // Luego aplicar el estado correspondiente según el método de pago cliente
        if (!metodoPagoCliente.Activo)
        {
            if (metodoPagoCliente.FechaEliminacion.HasValue)
            {
                // Fue eliminado (soft delete)
                var usuarioEliminacion = metodoPagoCliente.UsuarioEliminacion ?? usuarioCreacion;
                metodoPago.MarcarEliminacion(usuarioEliminacion);
            }
            else
            {
                // Solo está desactivado
                var usuarioModificacion = metodoPagoCliente.UsuarioModificacion ?? usuarioCreacion;
                metodoPago.Desactivar(usuarioModificacion);
            }
        }
        else if (metodoPagoCliente.FechaModificacion.HasValue && 
                 metodoPagoCliente.FechaCreacion.HasValue &&
                 metodoPagoCliente.FechaModificacion != metodoPagoCliente.FechaCreacion)
        {
            // Si fue modificado después de la creación, marcar como modificado
            var usuarioModificacion = metodoPagoCliente.UsuarioModificacion ?? usuarioCreacion;
            metodoPago.MarcarModificacion(usuarioModificacion);
        }

        return metodoPago;
    }
}
