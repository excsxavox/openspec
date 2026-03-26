using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Inmueble
/// </summary>
public class InmuebleRepositorio : IInmuebleRepositorio
{
    private const string ClaveLogMensaje = "Mensaje";
    
    private readonly VentasDbContext _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    public InmuebleRepositorio(
        VentasDbContext contexto,
        ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<(List<Inmueble> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarInmueblesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _contexto.Inmuebles
                .AsNoTracking()
                .Where(i => i.Activo);

            // Aplicar filtros
            query = AplicarFiltros(query, filtros);

            // Contar total (optimizado)
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            // Aplicar ordenamiento y paginación
            var resultados = await query
                .OrderByDescending(i => i.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar inmuebles",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<List<Inmueble>> ConsultarTodosAsync(
        ConsultarInmueblesFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _contexto.Inmuebles
                .AsNoTracking()
                .Where(i => i.Activo);

            // Aplicar filtros
            query = AplicarFiltros(query, filtros);

            // Aplicar ordenamiento
            var resultados = await query
                .OrderByDescending(i => i.FechaCreacion)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar todos los inmuebles",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<Inmueble?> ObtenerPorIdAsync(
        Guid idInmuebles,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Inmuebles
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.IdInmuebles == idInmuebles && i.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener inmueble por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<Inmueble?> ObtenerPorIdConTrackingAsync(
        Guid idInmuebles,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Inmuebles
                .FirstOrDefaultAsync(i => i.IdInmuebles == idInmuebles && i.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener inmueble por ID con tracking",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<Inmueble?> ObtenerPorIdVentasAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Inmuebles
                .AsNoTracking()
                .Where(i => i.IdVentas == idVentas && i.Activo)
                .OrderByDescending(i => i.FechaCreacion)
                .FirstOrDefaultAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener inmueble por IdVentas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<List<Inmueble>> ObtenerTodosPorIdVentasAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Inmuebles
                .AsNoTracking()
                .Where(i => i.IdVentas == idVentas && i.Activo)
                .OrderByDescending(i => i.FechaCreacion)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener todos los inmuebles por IdVentas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<Inmueble> CrearAsync(
        Inmueble inmueble,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _contexto.Inmuebles.AddAsync(inmueble, cancellationToken);
            await _contexto.SaveChangesAsync(cancellationToken);
            return inmueble;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear inmueble",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<Inmueble> ActualizarAsync(
        Inmueble inmueble,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var entry = _contexto.Entry(inmueble);
            if (entry.State == EntityState.Detached)
            {
                // La entidad viene de una consulta AsNoTracking; adjuntar y marcar como modificada para que SaveChanges persista todos los cambios (incl. DetalleEstructura)
                _contexto.Inmuebles.Attach(inmueble);
                entry.State = EntityState.Modified;
            }

            await _contexto.SaveChangesAsync(cancellationToken);
            return inmueble;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar inmueble",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Aplica los filtros de búsqueda a la consulta de inmuebles
    /// </summary>
    private static IQueryable<Inmueble> AplicarFiltros(
        IQueryable<Inmueble> query,
        ConsultarInmueblesFiltros filtros)
    {
        if (filtros.IdVentas.HasValue)
        {
            query = query.Where(i => i.IdVentas == filtros.IdVentas.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatTipoBien))
        {
            query = query.Where(i => i.IdCatTipoBien == filtros.IdCatTipoBien);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatProvincia))
        {
            query = query.Where(i => i.IdCatProvincia == filtros.IdCatProvincia);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatCiudad))
        {
            query = query.Where(i => i.IdCatCiudad == filtros.IdCatCiudad);
        }

        if (!string.IsNullOrWhiteSpace(filtros.Sector))
        {
            query = query.Where(i => i.Sector.Contains(filtros.Sector));
        }

        if (filtros.CumpleValidaciones.HasValue)
        {
            query = query.Where(i => i.CumpleValidaciones == filtros.CumpleValidaciones.Value);
        }

        return query;
    }
}
