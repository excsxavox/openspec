using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

public class VentaRepositorio : IVentaRepositorio
{
    private readonly VentasDbContext _context;
    private readonly ILogger<VentaRepositorio> _logger;

    public VentaRepositorio(
        VentasDbContext context,
        ILogger<VentaRepositorio> logger)
    {
        _context = context;
        _logger = logger;
        _logger.LogInformation("VentaRepositorio inicializado - Usando base de datos REAL");
    }

    public async Task<VentaEstadoActual?> ObtenerEstadoActualAsync(
        Guid ventaId,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Consultando estado actual de la venta {VentaId} desde base de datos",
                ventaId);

            if (_context == null)
            {
                _logger.LogError("VentasDbContext es null");
                return null;
            }

            var venta = await _context.Ventas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.IdVentas == ventaId, cancellationToken);

            if (venta == null)
            {
                _logger.LogWarning("Venta {VentaId} no encontrada en la base de datos", ventaId);
                return null;
            }

            return new VentaEstadoActual
            {
                VentaId = venta.IdVentas,
                EstadoActual = venta.IdCatEstado.ToString(), // IdCatEstado es Guid
                FechaCambio = venta.FechaModificacion ?? venta.FechaCreacion,
                EstadoAnterior = null
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al consultar estado de venta {VentaId}: {Mensaje}",
                ventaId,
                ex.Message);
            throw;
        }
    }

    public async Task<bool> ActualizarEstadoAsync(
        Guid ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Actualizando estado de venta {VentaId} a {NuevoEstado} por usuario {UsuarioId} en base de datos",
                ventaId, nuevoEstado, usuarioId);

            if (_context == null)
            {
                _logger.LogError("VentasDbContext es null");
                return false;
            }

            var venta = await _context.Ventas
                .FirstOrDefaultAsync(v => v.IdVentas == ventaId, cancellationToken);

            if (venta == null)
            {
                _logger.LogWarning("No se encontró la venta {VentaId} para actualizar el estado", ventaId);
                return false;
            }

            // Convertir string a Guid para IdCatEstado
            if (Guid.TryParse(nuevoEstado, out var estadoGuid))
            {
                venta.IdCatEstado = estadoGuid;
            }
            // Si no es un Guid válido, mantener el estado actual o usar un valor por defecto
            venta.FechaModificacion = DateTime.UtcNow;
            venta.UsuarioModificacion = usuarioId.ToString();

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Estado de venta {VentaId} actualizado exitosamente a {NuevoEstado}",
                ventaId, nuevoEstado);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al actualizar estado de venta {VentaId}: {Mensaje}",
                ventaId,
                ex.Message);
            throw;
        }
    }

    public async Task<(List<Venta> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarVentasFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.Ventas
                .AsNoTracking()
                .Where(v => v.Activo);

            // Aplicar filtros
            if (filtros.IdCompania.HasValue)
            {
                query = query.Where(v => v.IdCompania == filtros.IdCompania.Value);
            }

            if (filtros.IdVentas.HasValue)
            {
                query = query.Where(v => v.IdVentas == filtros.IdVentas.Value);
            }

            if (filtros.IdClienteTipoContratante.HasValue)
            {
                query = query.Where(v => v.IdClienteTipoContratante == filtros.IdClienteTipoContratante.Value);
            }

            if (filtros.IdClienteTipoTitular.HasValue)
            {
                query = query.Where(v => v.IdClienteTipoTitular == filtros.IdClienteTipoTitular.Value);
            }

            if (filtros.IdCatEtapa.HasValue)
            {
                query = query.Where(v => v.IdCatEtapa == filtros.IdCatEtapa.Value);
            }

            if (filtros.IdCatEstado.HasValue)
            {
                query = query.Where(v => v.IdCatEstado == filtros.IdCatEstado.Value);
            }

            if (filtros.IdCatTipoVenta.HasValue)
            {
                query = query.Where(v => v.IdCatTipoVenta == filtros.IdCatTipoVenta.Value);
            }

            if (filtros.IdVendedor.HasValue)
            {
                query = query.Where(v => v.IdVendedor == filtros.IdVendedor.Value);
            }

            if (filtros.IdGrupoProducto.HasValue)
            {
                query = query.Where(v => v.IdGrupoProducto == filtros.IdGrupoProducto.Value);
            }

            if (filtros.IdProducto.HasValue)
            {
                query = query.Where(v => v.IdProducto == filtros.IdProducto.Value);
            }

            if (filtros.IdPlan.HasValue)
            {
                query = query.Where(v => v.IdPlan == filtros.IdPlan.Value);
            }

            if (filtros.MontoMinimo.HasValue)
            {
                query = query.Where(v => v.Monto >= filtros.MontoMinimo.Value);
            }

            if (filtros.MontoMaximo.HasValue)
            {
                query = query.Where(v => v.Monto <= filtros.MontoMaximo.Value);
            }

            if (filtros.FechaCreacionDesde.HasValue)
            {
                query = query.Where(v => v.FechaCreacion >= filtros.FechaCreacionDesde.Value);
            }

            if (filtros.FechaCreacionHasta.HasValue)
            {
                query = query.Where(v => v.FechaCreacion <= filtros.FechaCreacionHasta.Value);
            }

            // Contar total (optimizado)
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            // Aplicar ordenamiento y paginación
            var resultados = await query
                .OrderByDescending(v => v.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar ventas: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<List<Venta>> ConsultarTodosAsync(
        ConsultarVentasFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.Ventas
                .AsNoTracking()
                .Where(v => v.Activo);

            // Aplicar filtros (mismo código que ConsultarAsync)
            if (filtros.IdCompania.HasValue)
            {
                query = query.Where(v => v.IdCompania == filtros.IdCompania.Value);
            }

            if (filtros.IdVentas.HasValue)
            {
                query = query.Where(v => v.IdVentas == filtros.IdVentas.Value);
            }

            if (filtros.IdClienteTipoContratante.HasValue)
            {
                query = query.Where(v => v.IdClienteTipoContratante == filtros.IdClienteTipoContratante.Value);
            }

            if (filtros.IdClienteTipoTitular.HasValue)
            {
                query = query.Where(v => v.IdClienteTipoTitular == filtros.IdClienteTipoTitular.Value);
            }

            if (filtros.IdCatEtapa.HasValue)
            {
                query = query.Where(v => v.IdCatEtapa == filtros.IdCatEtapa.Value);
            }

            if (filtros.IdCatEstado.HasValue)
            {
                query = query.Where(v => v.IdCatEstado == filtros.IdCatEstado.Value);
            }

            if (filtros.IdCatTipoVenta.HasValue)
            {
                query = query.Where(v => v.IdCatTipoVenta == filtros.IdCatTipoVenta.Value);
            }

            if (filtros.IdVendedor.HasValue)
            {
                query = query.Where(v => v.IdVendedor == filtros.IdVendedor.Value);
            }

            if (filtros.IdGrupoProducto.HasValue)
            {
                query = query.Where(v => v.IdGrupoProducto == filtros.IdGrupoProducto.Value);
            }

            if (filtros.IdProducto.HasValue)
            {
                query = query.Where(v => v.IdProducto == filtros.IdProducto.Value);
            }

            if (filtros.IdPlan.HasValue)
            {
                query = query.Where(v => v.IdPlan == filtros.IdPlan.Value);
            }

            if (filtros.MontoMinimo.HasValue)
            {
                query = query.Where(v => v.Monto >= filtros.MontoMinimo.Value);
            }

            if (filtros.MontoMaximo.HasValue)
            {
                query = query.Where(v => v.Monto <= filtros.MontoMaximo.Value);
            }

            if (filtros.FechaCreacionDesde.HasValue)
            {
                query = query.Where(v => v.FechaCreacion >= filtros.FechaCreacionDesde.Value);
            }

            if (filtros.FechaCreacionHasta.HasValue)
            {
                query = query.Where(v => v.FechaCreacion <= filtros.FechaCreacionHasta.Value);
            }

            // Aplicar ordenamiento
            var resultados = await query
                .OrderByDescending(v => v.FechaCreacion)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar todas las ventas: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Venta?> ObtenerPorIdAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Ventas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.IdVentas == idVentas && v.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener venta por ID: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Venta?> ObtenerPorIdConTrackingAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Ventas
                .FirstOrDefaultAsync(v => v.IdVentas == idVentas && v.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener venta por ID con tracking: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Venta> CrearAsync(
        Venta venta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.Ventas.AddAsync(venta, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return venta;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear venta: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Venta> ActualizarAsync(
        Venta venta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return venta;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar venta: {Mensaje}", ex.Message);
            throw;
        }
    }
}