using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Helpers;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Cliente
/// </summary>
public class ClienteRepositorio : IClienteRepositorio
{
    private readonly VentasDbContext _contexto;
    private readonly ILogger<ClienteRepositorio> _logger;

    public ClienteRepositorio(
        VentasDbContext contexto,
        ILogger<ClienteRepositorio> logger)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<(List<Entidades.Cliente> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarClientesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir query base
            var query = _contexto.Clientes
                .AsNoTracking()
                .Where(c => c.Activo);

            // Aplicar filtros
            query = AplicarFiltros(query, filtros);

            // Contar total (optimizado)
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            // Aplicar ordenamiento y paginación
            var resultados = await query
                .OrderByDescending(c => c.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar clientes: {Mensaje}", ex.Message);
            }
            throw;
        }
    }

    public async Task<List<Entidades.Cliente>> ConsultarTodosAsync(
        ConsultarClientesFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir query base
            var query = _contexto.Clientes
                .AsNoTracking()
                .Where(c => c.Activo);

            // Aplicar filtros
            query = AplicarFiltros(query, filtros);

            // Aplicar ordenamiento
            var resultados = await query
                .OrderByDescending(c => c.FechaCreacion)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al consultar todos los clientes: {Mensaje}", ex.Message);
            }
            throw;
        }
    }

    public async Task<Entidades.Cliente?> ObtenerPorIdAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.IdClientes == idCliente && c.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener cliente por ID: {Mensaje}", ex.Message);
            }
            throw;
        }
    }

    public async Task<Entidades.Cliente?> ObtenerPorIdConTrackingAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Clientes
                .FirstOrDefaultAsync(c => c.IdClientes == idCliente && c.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener cliente por ID con tracking: {Mensaje}", ex.Message);
            }
            throw;
        }
    }

    public async Task<Entidades.Cliente?> ObtenerPorIdIntervinienteAsync(
        Guid idInterviniente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.IdIntervinientes == idInterviniente && c.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener cliente por ID de interviniente: {Mensaje}", ex.Message);
            }
            throw;
        }
    }

    [Obsolete("Usar ObtenerPorIdIntervinienteAsync")]
    public async Task<Entidades.Cliente?> ObtenerPorIdPersonaAsync(
        Guid idPersona,
        CancellationToken cancellationToken = default)
    {
        // Mantener compatibilidad hacia atrás
        return await ObtenerPorIdIntervinienteAsync(idPersona, cancellationToken);
    }

    public async Task<Entidades.Cliente> CrearAsync(
        Entidades.Cliente cliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _contexto.Clientes.AddAsync(cliente, cancellationToken);
            await _contexto.SaveChangesAsync(cancellationToken);
            return cliente;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al crear cliente: {Mensaje}", ex.Message);
            }
            throw;
        }
    }

    public async Task<Entidades.Cliente> ActualizarAsync(
        Entidades.Cliente cliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La entidad ya debe estar siendo trackeada cuando llega aquí
            // Solo guardar cambios
            await _contexto.SaveChangesAsync(cancellationToken);
            return cliente;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al actualizar cliente: {Mensaje}", ex.Message);
            }
            throw;
        }
    }

    /// <summary>
    /// Aplica los filtros de búsqueda a la consulta de clientes
    /// </summary>
    private static IQueryable<Entidades.Cliente> AplicarFiltros(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros)
    {
        if (filtros.IdInterviniente.HasValue)
        {
            query = query.Where(c => c.IdIntervinientes == filtros.IdInterviniente.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatGenero))
        {
            query = query.Where(c => c.IdCatGenero == filtros.IdCatGenero);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatEstadoCivil))
        {
            query = query.Where(c => c.IdCatEstadoCivil == filtros.IdCatEstadoCivil);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatProvinciaResidencia))
        {
            query = query.Where(c => c.IdCatProvinciaResidencia == filtros.IdCatProvinciaResidencia);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatCiudadResidencia))
        {
            query = query.Where(c => c.IdCatCiudadResidencia == filtros.IdCatCiudadResidencia);
        }

        return query;
    }
}
