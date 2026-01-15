using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Interviniente
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public class IntervinienteRepositorio : IIntervinienteRepositorio
{
    private readonly VentasDbContext _contexto;
    private readonly ILogger<IntervinienteRepositorio> _logger;

    public IntervinienteRepositorio(
        VentasDbContext contexto,
        ILogger<IntervinienteRepositorio> logger)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<(List<Interviniente> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarIntervinientesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir query base
            var query = _contexto.Intervinientes
                .AsNoTracking()
                .Where(p => p.Activo);

            // Aplicar filtros
            query = AplicarFiltros(query, filtros);

            // Contar total (optimizado)
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            // Aplicar ordenamiento y paginación
            var resultados = await query
                .OrderByDescending(p => p.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar intervinientes: {Mensaje}", ex.Message);
            }
            throw;
        }
    }

    public async Task<List<Interviniente>> ConsultarTodosAsync(
        ConsultarIntervinientesFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir query base
            var query = _contexto.Intervinientes
                .AsNoTracking()
                .Where(p => p.Activo);

            // Aplicar filtros
            query = AplicarFiltros(query, filtros);

            // Aplicar ordenamiento
            var resultados = await query
                .OrderByDescending(p => p.FechaCreacion)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar todos los intervinientes: {Mensaje}", ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Aplica los filtros de búsqueda a la consulta de intervinientes
    /// </summary>
    private static IQueryable<Interviniente> AplicarFiltros(
        IQueryable<Interviniente> query,
        ConsultarIntervinientesFiltros filtros)
    {
        if (filtros.IdCompania.HasValue)
        {
            query = query.Where(p => p.IdCompania == filtros.IdCompania.Value);
        }

        if (filtros.IdIntervinientes.HasValue)
        {
            query = query.Where(p => p.IdIntervinientes == filtros.IdIntervinientes.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtros.NumeroIdentificacion))
        {
            query = query.Where(p => p.NumeroIdentificacion.Contains(filtros.NumeroIdentificacion));
        }

        if (!string.IsNullOrWhiteSpace(filtros.Nombres))
        {
            query = query.Where(p => p.Nombres.Contains(filtros.Nombres));
        }

        if (!string.IsNullOrWhiteSpace(filtros.Apellidos))
        {
            query = query.Where(p => p.Apellidos.Contains(filtros.Apellidos));
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatTipoIdentificacion))
        {
            query = query.Where(p => p.IdCatTipoIdentificacion == filtros.IdCatTipoIdentificacion);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatProvincia))
        {
            query = query.Where(p => p.IdCatProvincia == filtros.IdCatProvincia);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatCiudad))
        {
            query = query.Where(p => p.IdCatCiudad == filtros.IdCatCiudad);
        }

        return query;
    }

    public async Task<Interviniente?> ObtenerPorIdAsync(
        Guid idInterviniente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Sin tracking para consultas de solo lectura
            return await _contexto.Intervinientes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdIntervinientes == idInterviniente && p.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener interviniente por ID: {Mensaje}", ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Obtiene un interviniente por ID con tracking (para actualizaciones)
    /// </summary>
    public async Task<Interviniente?> ObtenerPorIdConTrackingAsync(
        Guid idInterviniente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Con tracking para poder actualizar después
            return await _contexto.Intervinientes
                .FirstOrDefaultAsync(p => p.IdIntervinientes == idInterviniente && p.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener interviniente por ID con tracking: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Interviniente?> ObtenerPorNumeroIdentificacionAsync(
        string numeroIdentificacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Intervinientes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.NumeroIdentificacion == numeroIdentificacion && p.Activo,
                    cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener interviniente por número de identificación: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Interviniente> CrearAsync(
        Interviniente interviniente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _contexto.Intervinientes.AddAsync(interviniente, cancellationToken);
            await _contexto.SaveChangesAsync(cancellationToken);
            return interviniente;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear interviniente: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Interviniente> ActualizarAsync(
        Interviniente interviniente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La entidad ya debe estar siendo trackeada cuando llega aquí
            // Solo guardar cambios
            await _contexto.SaveChangesAsync(cancellationToken);
            return interviniente;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar interviniente: {Mensaje}", ex.Message);
            throw;
        }
    }
}
