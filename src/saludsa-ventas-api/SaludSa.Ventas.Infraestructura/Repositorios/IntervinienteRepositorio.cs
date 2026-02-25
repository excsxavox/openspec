using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Entidades;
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
    private const string ClaveLogIdCompania = "IdCompania";
    private const string ClaveLogNumeroIdentificacion = "NumeroIdentificacion";
    private const string ClaveLogIdInterviniente = "IdInterviniente";
    
    private readonly VentasDbContext _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    public IntervinienteRepositorio(
        VentasDbContext contexto,
        ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            _loggerEventGrid.Error(
                "Error al consultar intervinientes",
                ex,
                new Dictionary<string, string>
                {
                    { "Pagina", pagina.ToString() },
                    { "TamanoPagina", tamanoPagina.ToString() },
                    { ClaveLogIdCompania, filtros.IdCompania?.ToString() ?? "N/A" },
                    { ClaveLogNumeroIdentificacion, filtros.NumeroIdentificacion ?? "N/A" }
                });
            throw new InvalidOperationException($"Error al consultar intervinientes con paginación. Página: {pagina}, Tamaño: {tamanoPagina}", ex);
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
            _loggerEventGrid.Error(
                "Error al consultar todos los intervinientes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCompania, filtros.IdCompania?.ToString() ?? "N/A" },
                    { ClaveLogNumeroIdentificacion, filtros.NumeroIdentificacion ?? "N/A" },
                    { "IdIntervinientes", filtros.IdIntervinientes?.ToString() ?? "N/A" }
                });
            var idCompaniaTexto = filtros.IdCompania.HasValue ? filtros.IdCompania.Value.ToString() : "N/A";
            throw new InvalidOperationException($"Error al consultar todos los intervinientes. IdCompania: {idCompaniaTexto}", ex);
        }
    }

    /// <summary>
    /// Aplica los filtros de búsqueda a la consulta de intervinientes
    /// </summary>
    private IQueryable<Interviniente> AplicarFiltros(
        IQueryable<Interviniente> query,
        ConsultarIntervinientesFiltros filtros)
    {
        // Validar que el cliente esté en la tabla de ventas (si se requiere)
        if (filtros.SoloConClienteEnVentas)
        {
            query = AplicarFiltroClienteEnVentas(query);
        }

        query = AplicarFiltrosBasicos(query, filtros);
        query = AplicarFiltrosTexto(query, filtros);
        query = AplicarFiltrosCatalogo(query, filtros);

        return query;
    }

    /// <summary>
    /// Aplica el filtro de validación de cliente en ventas mediante JOIN
    /// </summary>
    private IQueryable<Interviniente> AplicarFiltroClienteEnVentas(IQueryable<Interviniente> query)
    {
        // JOIN con Cliente y luego con Venta para validar que el cliente esté en ventas como IdClienteTipoTitular
        // Usar Distinct() para evitar duplicados cuando un cliente tiene múltiples ventas
        return (from interviniente in query
                join cliente in _contexto.Clientes on interviniente.IdIntervinientes equals cliente.IdIntervinientes
                join venta in _contexto.Ventas on cliente.IdClientes equals venta.IdClienteTipoTitular
                where cliente.Activo
                select interviniente).Distinct();
    }

    /// <summary>
    /// Aplica filtros básicos (IDs y campos simples)
    /// </summary>
    private static IQueryable<Interviniente> AplicarFiltrosBasicos(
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
            // Comparación exacta para búsqueda por cédula (no Contains para evitar falsos positivos)
            query = query.Where(p => p.NumeroIdentificacion == filtros.NumeroIdentificacion);
        }

        return query;
    }

    /// <summary>
    /// Aplica filtros de texto (nombres, apellidos, búsquedas LIKE)
    /// </summary>
    private static IQueryable<Interviniente> AplicarFiltrosTexto(
        IQueryable<Interviniente> query,
        ConsultarIntervinientesFiltros filtros)
    {
        if (!string.IsNullOrWhiteSpace(filtros.Nombres))
        {
            query = query.Where(p => p.Nombres != null && p.Nombres.Contains(filtros.Nombres));
        }

        if (!string.IsNullOrWhiteSpace(filtros.Apellidos))
        {
            query = query.Where(p => p.Apellidos != null && p.Apellidos.Contains(filtros.Apellidos));
        }

        // Filtro LIKE en nombres + apellidos combinados
        if (!string.IsNullOrWhiteSpace(filtros.NombresApellidos))
        {
            query = AplicarFiltroNombresApellidos(query, filtros.NombresApellidos);
        }

        // Filtro LIKE en número de identificación
        if (!string.IsNullOrWhiteSpace(filtros.NumeroIdentificacionLike))
        {
            var numeroBusqueda = filtros.NumeroIdentificacionLike!.Trim();
            query = query.Where(p => p.NumeroIdentificacion != null &&
                                     p.NumeroIdentificacion.Contains(numeroBusqueda));
        }

        // Búsqueda combinada: número de identificación (exacto/LIKE) O nombres/apellidos (LIKE)
        if (!string.IsNullOrWhiteSpace(filtros.TextoBusquedaCombinada))
        {
            query = AplicarFiltroBusquedaCombinada(query, filtros.TextoBusquedaCombinada);
        }

        return query;
    }

    /// <summary>
    /// Aplica filtro de búsqueda combinada: número de identificación (exacto/LIKE) O nombres/apellidos (LIKE)
    /// </summary>
    private static IQueryable<Interviniente> AplicarFiltroBusquedaCombinada(
        IQueryable<Interviniente> query,
        string textoBusqueda)
    {
        var textoBusquedaTrimmed = textoBusqueda.Trim();
        
        // Buscar por:
        // 1. Número de identificación exacto
        // 2. Número de identificación parcial (LIKE)
        // 3. Nombres/apellidos combinados (LIKE)
        return query.Where(p =>
            // Número de identificación exacto
            (p.NumeroIdentificacion != null && p.NumeroIdentificacion == textoBusquedaTrimmed) ||
            // Número de identificación parcial (LIKE)
            (p.NumeroIdentificacion != null && p.NumeroIdentificacion.Contains(textoBusquedaTrimmed)) ||
            // Nombres (LIKE)
            (p.Nombres != null && p.Nombres.Contains(textoBusquedaTrimmed)) ||
            // Apellidos (LIKE)
            (p.Apellidos != null && p.Apellidos.Contains(textoBusquedaTrimmed)) ||
            // Nombres + Apellidos combinados (LIKE)
            (p.Nombres != null && p.Apellidos != null &&
             (p.Nombres + " " + p.Apellidos).Contains(textoBusquedaTrimmed)));
    }

    /// <summary>
    /// Aplica filtro de búsqueda en nombres y apellidos combinados
    /// </summary>
    private static IQueryable<Interviniente> AplicarFiltroNombresApellidos(
        IQueryable<Interviniente> query,
        string nombresApellidos)
    {
        const string SeparadorNombresApellidos = " ";
        var textoBusqueda = nombresApellidos.Trim();
        return query.Where(p => 
            (p.Nombres != null && p.Nombres.Contains(textoBusqueda)) ||
            (p.Apellidos != null && p.Apellidos.Contains(textoBusqueda)) ||
            (p.Nombres != null && p.Apellidos != null && 
             (p.Nombres + SeparadorNombresApellidos + p.Apellidos).Contains(textoBusqueda)));
    }

    /// <summary>
    /// Aplica filtros de catálogo (tipo identificación, provincia, ciudad)
    /// </summary>
    private static IQueryable<Interviniente> AplicarFiltrosCatalogo(
        IQueryable<Interviniente> query,
        ConsultarIntervinientesFiltros filtros)
    {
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
            // Primero intentar obtener sin filtro de Activo para diagnosticar
            var interviniente = await _contexto.Intervinientes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdIntervinientes == idInterviniente, cancellationToken);
            
            if (interviniente == null)
            {
                _loggerEventGrid.Warning(
                    "Interviniente no encontrado en la base de datos",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdInterviniente, idInterviniente.ToString() }
                    });
                return null;
            }
            
            if (!interviniente.Activo)
            {
                _loggerEventGrid.Warning(
                    "Interviniente encontrado pero está inactivo",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdInterviniente, idInterviniente.ToString() },
                        { "Activo", interviniente.Activo.ToString() }
                    });
                return null;
            }
            
            return interviniente;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener interviniente por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdInterviniente, idInterviniente.ToString() },
                    { "ExceptionType", ex.GetType().Name },
                    { "ExceptionMessage", ex.Message },
                    { "InnerException", ex.InnerException?.Message ?? "N/A" }
                });
            throw new InvalidOperationException($"Error al obtener interviniente por ID: {idInterviniente}. Detalle: {ex.Message}", ex);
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
            _loggerEventGrid.Error(
                "Error al obtener interviniente por ID con tracking",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdInterviniente, idInterviniente.ToString() }
                });
            throw new InvalidOperationException($"Error al obtener interviniente por ID con tracking: {idInterviniente}", ex);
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
            _loggerEventGrid.Error(
                "Error al obtener interviniente por número de identificación",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "N/A" }
                });
            throw new InvalidOperationException($"Error al obtener interviniente por número de identificación: {numeroIdentificacion}", ex);
        }
    }

    /// <summary>
    /// Obtiene un interviniente por número de identificación y compañía, incluyendo inactivos.
    /// Sirve para detectar registros dados de baja y reactivarlos en lugar de crear duplicados.
    /// </summary>
    public async Task<Interviniente?> ObtenerPorNumeroIdentificacionYCompaniaIncluyendoInactivosAsync(
        string numeroIdentificacion,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Intervinientes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.NumeroIdentificacion == numeroIdentificacion && p.IdCompania == idCompania,
                    cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener interviniente por número de identificación y compañía",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogNumeroIdentificacion, numeroIdentificacion ?? "N/A" },
                    { ClaveLogIdCompania, idCompania.ToString() }
                });
            throw new InvalidOperationException(
                $"Error al obtener interviniente por número de identificación y compañía: {numeroIdentificacion}", ex);
        }
    }

    public async Task<List<Interviniente>> ObtenerPorIdsAsync(
        IEnumerable<Guid> idsIntervinientes,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idsList = idsIntervinientes.ToList();
            if (idsList.Count == 0)
            {
                return new List<Interviniente>();
            }
            return await _contexto.Intervinientes
                .AsNoTracking()
                .Where(i => idsList.Contains(i.IdIntervinientes) && i.Activo)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener intervinientes por IDs",
                ex,
                new Dictionary<string, string>
                {
                    { "CantidadIds", idsIntervinientes.Count().ToString() }
                });
            throw new InvalidOperationException("Error al obtener intervinientes por IDs", ex);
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
            _loggerEventGrid.Error(
                "Error al crear interviniente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdInterviniente, interviniente.IdIntervinientes.ToString() },
                    { ClaveLogIdCompania, interviniente.IdCompania.ToString() },
                    { ClaveLogNumeroIdentificacion, interviniente.NumeroIdentificacion ?? "N/A" }
                });
            throw new InvalidOperationException($"Error al crear interviniente. ID: {interviniente.IdIntervinientes}", ex);
        }
    }

    public async Task<Interviniente> ActualizarAsync(
        Interviniente interviniente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La entidad ya debe estar siendo trackeada cuando llega aquí
            // Marcar explícitamente como modificada para asegurar que se guarde
            var entry = _contexto.Entry(interviniente);
            if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            {
                _contexto.Intervinientes.Attach(interviniente);
            }
            entry.State = Microsoft.EntityFrameworkCore.EntityState.Modified;
            
            // Guardar cambios
            await _contexto.SaveChangesAsync(cancellationToken);
            return interviniente;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar interviniente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdInterviniente, interviniente.IdIntervinientes.ToString() },
                    { ClaveLogIdCompania, interviniente.IdCompania.ToString() }
                });
            throw new InvalidOperationException($"Error al actualizar interviniente. ID: {interviniente.IdIntervinientes}", ex);
        }
    }
}
