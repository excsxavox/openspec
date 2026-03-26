using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Documento
/// </summary>
public class DocumentoRepositorio : IDocumentoRepositorio
{
    private const string ClaveLogMensaje = "Mensaje";
    
    private readonly VentasDbContext _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    public DocumentoRepositorio(
        VentasDbContext contexto,
        ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<(List<Documento> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarDocumentosFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _contexto.Documentos
                .AsNoTracking()
                .Where(d => d.Activo);

            // Aplicar filtros
            query = AplicarFiltros(query, filtros);

            // Contar total (optimizado)
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            // Aplicar ordenamiento y paginación
            var resultados = await query
                .OrderByDescending(d => d.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar documentos",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar documentos", ex);
        }
    }

    public async Task<List<Documento>> ConsultarTodosAsync(
        ConsultarDocumentosFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _contexto.Documentos
                .AsNoTracking()
                .Where(d => d.Activo);

            // Aplicar filtros
            query = AplicarFiltros(query, filtros);

            // Aplicar ordenamiento
            var resultados = await query
                .OrderByDescending(d => d.FechaCreacion)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar todos los documentos",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar todos los documentos", ex);
        }
    }

    public async Task<Documento?> ObtenerPorIdAsync(
        Guid idDocumentos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Documentos
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.IdDocumentos == idDocumentos && d.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener documento por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al obtener documento por ID", ex);
        }
    }

    public async Task<Documento?> ObtenerPorIdConTrackingAsync(
        Guid idDocumentos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Documentos
                .FirstOrDefaultAsync(d => d.IdDocumentos == idDocumentos && d.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener documento por ID con tracking",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al obtener documento por ID con tracking", ex);
        }
    }

    public async Task<List<Documento>> ObtenerPorIdVentasAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Documentos
                .AsNoTracking()
                .Where(d => d.IdVentas == idVentas && d.Activo)
                .OrderByDescending(d => d.FechaCreacion)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener documentos por IdVentas",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al obtener documentos por IdVentas", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, List<Documento>>> ObtenerPorIdsVentasAsync(
        IReadOnlyList<Guid> idsVentas,
        CancellationToken cancellationToken = default)
    {
        if (idsVentas == null || idsVentas.Count == 0)
        {
            return new Dictionary<Guid, List<Documento>>();
        }

        try
        {
            var documentos = await _contexto.Documentos
                .AsNoTracking()
                .Where(d => idsVentas.Contains(d.IdVentas) && d.Activo)
                .OrderByDescending(d => d.FechaCreacion)
                .ToListAsync(cancellationToken);

            return documentos
                .GroupBy(d => d.IdVentas)
                .ToDictionary(g => g.Key, g => g.ToList());
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener documentos por IdsVentas",
                ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            throw new ErrorOperacionException("Error al obtener documentos por IdsVentas", ex);
        }
    }

    public async Task<Documento> CrearAsync(
        Documento documento,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _contexto.Documentos.AddAsync(documento, cancellationToken);
            await _contexto.SaveChangesAsync(cancellationToken);
            return documento;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear documento",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al crear documento", ex);
        }
    }

    public async Task<Documento> ActualizarAsync(
        Documento documento,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La entidad ya debe estar siendo trackeada cuando llega aquí
            // Solo guardar cambios
            await _contexto.SaveChangesAsync(cancellationToken);
            return documento;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar documento",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw new ErrorOperacionException("Error al actualizar documento", ex);
        }
    }

    public async Task<Documento?> ObtenerPorNumeroCertificadoConTrackingAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Documentos
                .FirstOrDefaultAsync(
                    d => d.NumeroCertificado == numeroCertificado && d.Activo, 
                    cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener documento por numero de certificado",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message },
                    { "NumeroCertificado", numeroCertificado }
                });
            throw new ErrorOperacionException("Error al obtener documento por numero de certificado", ex);
        }
    }

    /// <summary>
    /// Aplica los filtros de búsqueda a la consulta de documentos
    /// </summary>
    private static IQueryable<Documento> AplicarFiltros(
        IQueryable<Documento> query,
        ConsultarDocumentosFiltros filtros)
    {
        if (filtros.IdVentas.HasValue)
        {
            query = query.Where(d => d.IdVentas == filtros.IdVentas.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatTipoDocumento))
        {
            query = query.Where(d => d.IdCatTipoDocumento == filtros.IdCatTipoDocumento);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatEstadoDocumento))
        {
            query = query.Where(d => d.IdCatEstadoDocumento == filtros.IdCatEstadoDocumento);
        }

        if (!string.IsNullOrWhiteSpace(filtros.NumeroCertificado))
        {
            query = query.Where(d => d.NumeroCertificado != null && d.NumeroCertificado.Contains(filtros.NumeroCertificado));
        }

        if (filtros.IdGeneradoPorUsuario.HasValue)
        {
            query = query.Where(d => d.IdGeneradoPorUsuario == filtros.IdGeneradoPorUsuario.Value);
        }

        if (filtros.FechaGeneracionDesde.HasValue)
        {
            query = query.Where(d => d.FechaGeneracion >= filtros.FechaGeneracionDesde.Value);
        }

        if (filtros.FechaGeneracionHasta.HasValue)
        {
            query = query.Where(d => d.FechaGeneracion <= filtros.FechaGeneracionHasta.Value);
        }

        return query;
    }
}
