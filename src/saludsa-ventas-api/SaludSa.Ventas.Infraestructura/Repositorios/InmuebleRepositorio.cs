using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Inmueble
/// </summary>
public class InmuebleRepositorio : IInmuebleRepositorio
{
    private readonly VentasDbContext _contexto;
    private readonly ILogger<InmuebleRepositorio> _logger;

    public InmuebleRepositorio(
        VentasDbContext contexto,
        ILogger<InmuebleRepositorio> logger)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
            if (filtros.IdVentas.HasValue)
            {
                query = query.Where(i => i.IdVentas == filtros.IdVentas.Value);
            }

            if (filtros.IdCatTipoBien.HasValue)
            {
                query = query.Where(i => i.IdCatTipoBien == filtros.IdCatTipoBien.Value);
            }

            if (filtros.IdCatProvincia.HasValue)
            {
                query = query.Where(i => i.IdCatProvincia == filtros.IdCatProvincia.Value);
            }

            if (filtros.IdCatCiudad.HasValue)
            {
                query = query.Where(i => i.IdCatCiudad == filtros.IdCatCiudad.Value);
            }

            if (!string.IsNullOrWhiteSpace(filtros.Sector))
            {
                query = query.Where(i => i.Sector.Contains(filtros.Sector));
            }

            if (filtros.CumpleValidaciones.HasValue)
            {
                query = query.Where(i => i.CumpleValidaciones == filtros.CumpleValidaciones.Value);
            }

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
            _logger.LogError(ex, "Error al consultar inmuebles: {Mensaje}", ex.Message);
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

            // Aplicar filtros (mismo código que ConsultarAsync)
            if (filtros.IdVentas.HasValue)
            {
                query = query.Where(i => i.IdVentas == filtros.IdVentas.Value);
            }

            if (filtros.IdCatTipoBien.HasValue)
            {
                query = query.Where(i => i.IdCatTipoBien == filtros.IdCatTipoBien.Value);
            }

            if (filtros.IdCatProvincia.HasValue)
            {
                query = query.Where(i => i.IdCatProvincia == filtros.IdCatProvincia.Value);
            }

            if (filtros.IdCatCiudad.HasValue)
            {
                query = query.Where(i => i.IdCatCiudad == filtros.IdCatCiudad.Value);
            }

            if (!string.IsNullOrWhiteSpace(filtros.Sector))
            {
                query = query.Where(i => i.Sector.Contains(filtros.Sector));
            }

            if (filtros.CumpleValidaciones.HasValue)
            {
                query = query.Where(i => i.CumpleValidaciones == filtros.CumpleValidaciones.Value);
            }

            // Aplicar ordenamiento
            var resultados = await query
                .OrderByDescending(i => i.FechaCreacion)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar todos los inmuebles: {Mensaje}", ex.Message);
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
            _logger.LogError(ex, "Error al obtener inmueble por ID: {Mensaje}", ex.Message);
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
            _logger.LogError(ex, "Error al obtener inmueble por ID con tracking: {Mensaje}", ex.Message);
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
                .FirstOrDefaultAsync(i => i.IdVentas == idVentas && i.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener inmueble por IdVentas: {Mensaje}", ex.Message);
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
            _logger.LogError(ex, "Error al obtener todos los inmuebles por IdVentas: {Mensaje}", ex.Message);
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
            _logger.LogError(ex, "Error al crear inmueble: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Inmueble> ActualizarAsync(
        Inmueble inmueble,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La entidad ya debe estar siendo trackeada cuando llega aquí
            // Solo guardar cambios
            await _contexto.SaveChangesAsync(cancellationToken);
            return inmueble;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar inmueble: {Mensaje}", ex.Message);
            throw;
        }
    }
}
