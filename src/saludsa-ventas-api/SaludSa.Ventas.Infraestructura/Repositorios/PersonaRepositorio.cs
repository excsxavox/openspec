using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Persona
/// </summary>
public class PersonaRepositorio : IPersonaRepositorio
{
    private readonly VentasDbContext _contexto;
    private readonly ILogger<PersonaRepositorio> _logger;

    public PersonaRepositorio(
        VentasDbContext contexto,
        ILogger<PersonaRepositorio> logger)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<(List<Persona> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarPersonasFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir query base
            var query = _contexto.Personas
                .AsNoTracking()
                .Where(p => p.Activo);

            // Aplicar filtros
            if (filtros.IdCompania.HasValue)
            {
                query = query.Where(p => p.IdCompania == filtros.IdCompania.Value);
            }

            if (filtros.IdPersonas.HasValue)
            {
                query = query.Where(p => p.IdPersonas == filtros.IdPersonas.Value);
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

            if (filtros.IdCatTipoIdentificacion.HasValue)
            {
                query = query.Where(p => p.IdCatTipoIdentificacion == filtros.IdCatTipoIdentificacion.Value);
            }

            if (filtros.IdCatProvincia.HasValue)
            {
                query = query.Where(p => p.IdCatProvincia == filtros.IdCatProvincia.Value);
            }

            if (filtros.IdCatCiudad.HasValue)
            {
                query = query.Where(p => p.IdCatCiudad == filtros.IdCatCiudad.Value);
            }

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
            _logger.LogError(ex, "Error al consultar personas: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<List<Persona>> ConsultarTodosAsync(
        ConsultarPersonasFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir query base
            var query = _contexto.Personas
                .AsNoTracking()
                .Where(p => p.Activo);

            // Aplicar filtros
            if (filtros.IdCompania.HasValue)
            {
                query = query.Where(p => p.IdCompania == filtros.IdCompania.Value);
            }

            if (filtros.IdPersonas.HasValue)
            {
                query = query.Where(p => p.IdPersonas == filtros.IdPersonas.Value);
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

            if (filtros.IdCatTipoIdentificacion.HasValue)
            {
                query = query.Where(p => p.IdCatTipoIdentificacion == filtros.IdCatTipoIdentificacion.Value);
            }

            if (filtros.IdCatProvincia.HasValue)
            {
                query = query.Where(p => p.IdCatProvincia == filtros.IdCatProvincia.Value);
            }

            if (filtros.IdCatCiudad.HasValue)
            {
                query = query.Where(p => p.IdCatCiudad == filtros.IdCatCiudad.Value);
            }

            // Aplicar ordenamiento
            var resultados = await query
                .OrderByDescending(p => p.FechaCreacion)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar todas las personas: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Persona?> ObtenerPorIdAsync(
        Guid idPersona,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Sin tracking para consultas de solo lectura
            return await _contexto.Personas
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdPersonas == idPersona && p.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener persona por ID: {Mensaje}", ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Obtiene una persona por ID con tracking (para actualizaciones)
    /// </summary>
    public async Task<Persona?> ObtenerPorIdConTrackingAsync(
        Guid idPersona,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Con tracking para poder actualizar después
            return await _contexto.Personas
                .FirstOrDefaultAsync(p => p.IdPersonas == idPersona && p.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener persona por ID con tracking: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Persona?> ObtenerPorNumeroIdentificacionAsync(
        string numeroIdentificacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Personas
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.NumeroIdentificacion == numeroIdentificacion && p.Activo,
                    cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener persona por número de identificación: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Persona> CrearAsync(
        Persona persona,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _contexto.Personas.AddAsync(persona, cancellationToken);
            await _contexto.SaveChangesAsync(cancellationToken);
            return persona;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear persona: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<Persona> ActualizarAsync(
        Persona persona,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La entidad ya debe estar siendo trackeada cuando llega aquí
            // Solo guardar cambios
            await _contexto.SaveChangesAsync(cancellationToken);
            return persona;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar persona: {Mensaje}", ex.Message);
            throw;
        }
    }
}
