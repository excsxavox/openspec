using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities.Fecha;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Puertos;
using SaludSa.Requerimientos.Infraestructura.Persistencia;

namespace SaludSa.Requerimientos.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Solicitud
/// </summary>
public class RepositorioSolicitud : IRepositorioSolicitud
{
    private const string ClaveExceptionType = "ExceptionType";
    private const string ClaveExceptionMessage = "ExceptionMessage";
    private const string ClaveIdClientes = "IdClientes";

    private readonly RequerimientosContextoDb _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del repositorio
    /// </summary>
    /// <param name="contexto">Contexto de base de datos</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public RepositorioSolicitud(
        RequerimientosContextoDb contexto,
        ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Crea una nueva solicitud con sus teléfonos de contacto relacionados
    /// </summary>
    /// <param name="solicitud">Solicitud a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Solicitud creada con sus relaciones cargadas</returns>
    public async Task<Solicitud> CrearAsync(
        Solicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Agregar la solicitud y sus teléfonos de contacto al contexto
            await _contexto.Solicitudes.AddAsync(solicitud, cancellationToken);

            // Guardar cambios (EF Core manejará la transacción automáticamente)
            await _contexto.SaveChangesAsync(cancellationToken);

            // Recargar la entidad con sus relaciones para asegurar la sincronización completa
            await _contexto.Entry(solicitud)
                .Collection(s => s.TelefonosContacto)
                .LoadAsync(cancellationToken);

            return solicitud;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear solicitud",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdClientes, solicitud.IdClientes.ToString() },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al crear la solicitud", ex);
        }
    }

    /// <summary>
    /// Consulta requerimientos con los filtros especificados (paginado)
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Número de página (inicia en 1)</param>
    /// <param name="tamanoPagina">Tamaño de página</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con lista de requerimientos y total de registros</returns>
    public async Task<(List<Solicitud> Datos, int TotalRegistros)> ConsultarRequerimientosAsync(
        ConsultarRequerimientosRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = ConstruirQueryConsulta(request);

            // Optimización: Usar helper centralizado para COUNT optimizado
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            // Paginación - Ordenar por FechaCreacion descendente
            // Incluir teléfonos de contacto activos
            var resultados = await query
                .Include(s => s.TelefonosContacto.Where(t => t.Activo && t.FechaEliminacion == null))
                .OrderByDescending(s => s.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            // Rehidratar estados para cada solicitud
            foreach (var solicitud in resultados)
            {
                solicitud.RehidratarState();
            }

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar requerimientos",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al consultar requerimientos", ex);
        }
    }

    /// <summary>
    /// Consulta requerimientos con los filtros especificados (sin paginación)
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista completa de requerimientos</returns>
    public async Task<List<Solicitud>> ConsultarRequerimientosSinPaginacionAsync(
        ConsultarRequerimientosRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = ConstruirQueryConsulta(request);

            // Incluir teléfonos de contacto activos
            var resultados = await query
                .Include(s => s.TelefonosContacto.Where(t => t.Activo && t.FechaEliminacion == null))
                .OrderByDescending(s => s.FechaCreacion)
                .ToListAsync(cancellationToken);

            // Rehidratar estados para cada solicitud
            foreach (var solicitud in resultados)
            {
                solicitud.RehidratarState();
            }

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar requerimientos sin paginación",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al consultar requerimientos", ex);
        }
    }

    /// <summary>
    /// Construye la query base con los filtros aplicados
    /// </summary>
    /// <param name="request">Filtros de la consulta</param>
    /// <returns>Query configurada con todos los filtros aplicados</returns>
    private IQueryable<Solicitud> ConstruirQueryConsulta(ConsultarRequerimientosRequest request)
    {
        var query = _contexto.Solicitudes
            .AsNoTracking()
            .AsQueryable();

        // Filtro por ID de solicitud
        if (request.IdSolicitudes.HasValue)
        {
            query = query.Where(s => s.IdSolicitudes == request.IdSolicitudes.Value);
        }

        // Filtro por estado
        if (!string.IsNullOrWhiteSpace(request.IdCatEstadoSolicitud))
        {
            query = query.Where(s => s.IdCatEstadoSolicitud == request.IdCatEstadoSolicitud);
        }

        // Filtro por cliente
        if (request.IdClientes.HasValue)
        {
            query = query.Where(s => s.IdClientes == request.IdClientes.Value);
        }

        // Filtro por tipo de solicitud
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoSolicitud))
        {
            query = query.Where(s => s.IdCatTipoSolicitud == request.IdCatTipoSolicitud);
        }

        // Filtro por usuario asignado
        if (request.IdUsuarioAsignado.HasValue)
        {
            query = query.Where(s => s.IdUsuarioAsignado == request.IdUsuarioAsignado.Value);
        }

        // Filtro por fechas
        if (!string.IsNullOrWhiteSpace(request.FechaDesde))
        {
            var fechaDesde = Formato.StringToDateTime(request.FechaDesde);
            if (fechaDesde.HasValue)
            {
                query = query.Where(s => s.FechaCreacion >= fechaDesde.Value);
            }
        }

        if (!string.IsNullOrWhiteSpace(request.FechaHasta))
        {
            var fechaHasta = Formato.StringToDateTime(request.FechaHasta);
            if (fechaHasta.HasValue)
            {
                var fechaHastaExclusiva = fechaHasta.Value.AddDays(1);
                query = query.Where(s => s.FechaCreacion < fechaHastaExclusiva);
            }
        }

        // Excluir eliminados
        query = query.Where(s => s.FechaEliminacion == null);

        return query;
    }
}
