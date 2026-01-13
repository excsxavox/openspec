using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using SaludSa.Ventas.Core.ZonificacionVenta.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de ZonificacionVenta
/// </summary>
public class ZonificacionVentaRepositorio : IZonificacionVentaRepositorio
{
    private readonly VentasDbContext _context;
    private readonly ILogger<ZonificacionVentaRepositorio> _logger;

    public ZonificacionVentaRepositorio(
        VentasDbContext context,
        ILogger<ZonificacionVentaRepositorio> logger)
    {
        _context = context;
        _logger = logger;
        _logger.LogInformation("ZonificacionVentaRepositorio inicializado");
    }

    public async Task<(List<ZonificacionVenta> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarZonificacionVentaFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.ZonificacionesVenta
                .AsNoTracking()
                .Where(z => z.Activo);

            query = AplicarFiltros(query, filtros);

            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            var resultados = await query
                .OrderByDescending(z => z.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar zonificaciones de venta: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<List<ZonificacionVenta>> ConsultarTodosAsync(
        ConsultarZonificacionVentaFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.ZonificacionesVenta
                .AsNoTracking()
                .Where(z => z.Activo);

            query = AplicarFiltros(query, filtros);

            return await query
                .OrderByDescending(z => z.FechaCreacion)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar todas las zonificaciones: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<ZonificacionVenta?> ObtenerPorIdAsync(
        Guid idZonificacionVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ZonificacionesVenta
                .AsNoTracking()
                .FirstOrDefaultAsync(z => z.IdZonificacionVenta == idZonificacionVenta && z.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener zonificación por ID: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<ZonificacionVenta?> ObtenerPorIdConTrackingAsync(
        Guid idZonificacionVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ZonificacionesVenta
                .FirstOrDefaultAsync(z => z.IdZonificacionVenta == idZonificacionVenta && z.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener zonificación con tracking: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<ZonificacionVenta> CrearAsync(
        ZonificacionVenta zonificacionVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Intentando crear zonificación: IdZonificacionVenta={Id}, IdLugar={IdLugar}, IdUsuario={IdUsuario}, IdCompania={IdCompania}",
                zonificacionVenta.IdZonificacionVenta,
                zonificacionVenta.IdLugar,
                zonificacionVenta.IdUsuario,
                zonificacionVenta.IdCompania);
                
            await _context.ZonificacionesVenta.AddAsync(zonificacionVenta, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return zonificacionVenta;
        }
        catch (Exception ex)
        {
            // Capturar la excepción interna para diagnóstico
            var innerMessage = ex.InnerException?.Message ?? "Sin excepción interna";
            var innerInnerMessage = ex.InnerException?.InnerException?.Message ?? "Sin excepción interna anidada";
            
            _logger.LogError(ex, 
                "Error al crear zonificación de venta: {Mensaje}. Inner: {Inner}. InnerInner: {InnerInner}", 
                ex.Message, 
                innerMessage,
                innerInnerMessage);
            throw;
        }
    }

    public async Task<ZonificacionVenta> ActualizarAsync(
        ZonificacionVenta zonificacionVenta,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return zonificacionVenta;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar zonificación de venta: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<bool> EliminarAsync(
        Guid idZonificacionVenta,
        string usuarioEliminacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var zonificacion = await _context.ZonificacionesVenta
                .FirstOrDefaultAsync(z => z.IdZonificacionVenta == idZonificacionVenta && z.Activo, cancellationToken);

            if (zonificacion == null)
                return false;

            zonificacion.Activo = false;
            zonificacion.FechaEliminacion = DateTime.UtcNow;
            zonificacion.UsuarioEliminacion = usuarioEliminacion;
            zonificacion.FechaModificacion = DateTime.UtcNow;
            zonificacion.UsuarioModificacion = usuarioEliminacion;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar zonificación de venta: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<List<ZonificacionVenta>> ObtenerPorUsuarioAsync(
        Guid idUsuario,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ZonificacionesVenta
                .AsNoTracking()
                .Where(z => z.IdUsuario == idUsuario && z.IdCompania == idCompania && z.Activo)
                .OrderByDescending(z => z.FechaCreacion)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener zonificaciones por usuario: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<List<ZonificacionVenta>> ObtenerPorLugarAsync(
        Guid idLugar,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ZonificacionesVenta
                .AsNoTracking()
                .Where(z => z.IdLugar == idLugar && z.IdCompania == idCompania && z.Activo)
                .OrderByDescending(z => z.FechaCreacion)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener zonificaciones por lugar: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<bool> ExisteAsync(
        Guid idUsuario,
        Guid idLugar,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ZonificacionesVenta
                .AsNoTracking()
                .AnyAsync(z => 
                    z.IdUsuario == idUsuario && 
                    z.IdLugar == idLugar && 
                    z.IdCompania == idCompania && 
                    z.Activo, 
                    cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar existencia de zonificación: {Mensaje}", ex.Message);
            throw;
        }
    }

    private static IQueryable<ZonificacionVenta> AplicarFiltros(
        IQueryable<ZonificacionVenta> query,
        ConsultarZonificacionVentaFiltros filtros)
    {
        if (filtros.IdCompania.HasValue)
            query = query.Where(z => z.IdCompania == filtros.IdCompania.Value);

        if (filtros.IdZonificacionVenta.HasValue)
            query = query.Where(z => z.IdZonificacionVenta == filtros.IdZonificacionVenta.Value);

        if (filtros.IdUsuario.HasValue)
            query = query.Where(z => z.IdUsuario == filtros.IdUsuario.Value);

        if (filtros.IdLugar.HasValue)
            query = query.Where(z => z.IdLugar == filtros.IdLugar.Value);

        if (filtros.Activo.HasValue)
            query = query.Where(z => z.Activo == filtros.Activo.Value);

        if (filtros.FechaCreacionDesde.HasValue)
            query = query.Where(z => z.FechaCreacion >= filtros.FechaCreacionDesde.Value);

        if (filtros.FechaCreacionHasta.HasValue)
            query = query.Where(z => z.FechaCreacion <= filtros.FechaCreacionHasta.Value);

        return query;
    }
}
