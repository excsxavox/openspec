using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Documento
/// </summary>
public class DocumentoRepositorio : IDocumentoRepositorio
{
    private readonly VentasDbContext _contexto;
    private readonly ILogger<DocumentoRepositorio> _logger;

    public DocumentoRepositorio(
        VentasDbContext contexto,
        ILogger<DocumentoRepositorio> logger)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
            if (filtros.IdVentas.HasValue)
            {
                query = query.Where(d => d.IdVentas == filtros.IdVentas.Value);
            }

            if (filtros.IdCatTipoDocumento.HasValue)
            {
                query = query.Where(d => d.IdCatTipoDocumento == filtros.IdCatTipoDocumento.Value);
            }

            if (filtros.IdCatEstadoDocumento.HasValue)
            {
                query = query.Where(d => d.IdCatEstadoDocumento == filtros.IdCatEstadoDocumento.Value);
            }

            if (!string.IsNullOrWhiteSpace(filtros.NumeroCertificado))
            {
                query = query.Where(d => d.NumeroCertificado.Contains(filtros.NumeroCertificado));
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
            _logger.LogError(ex, "Error al consultar documentos: {Mensaje}", ex.Message);
            throw;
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

            // Aplicar filtros (mismo código que ConsultarAsync)
            if (filtros.IdVentas.HasValue)
            {
                query = query.Where(d => d.IdVentas == filtros.IdVentas.Value);
            }

            if (filtros.IdCatTipoDocumento.HasValue)
            {
                query = query.Where(d => d.IdCatTipoDocumento == filtros.IdCatTipoDocumento.Value);
            }

            if (filtros.IdCatEstadoDocumento.HasValue)
            {
                query = query.Where(d => d.IdCatEstadoDocumento == filtros.IdCatEstadoDocumento.Value);
            }

            if (!string.IsNullOrWhiteSpace(filtros.NumeroCertificado))
            {
                query = query.Where(d => d.NumeroCertificado.Contains(filtros.NumeroCertificado));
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

            // Aplicar ordenamiento
            var resultados = await query
                .OrderByDescending(d => d.FechaCreacion)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar todos los documentos: {Mensaje}", ex.Message);
            throw;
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
            _logger.LogError(ex, "Error al obtener documento por ID: {Mensaje}", ex.Message);
            throw;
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
            _logger.LogError(ex, "Error al obtener documento por ID con tracking: {Mensaje}", ex.Message);
            throw;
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
            _logger.LogError(ex, "Error al obtener documentos por IdVentas: {Mensaje}", ex.Message);
            throw;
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
            _logger.LogError(ex, "Error al crear documento: {Mensaje}", ex.Message);
            throw;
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
            _logger.LogError(ex, "Error al actualizar documento: {Mensaje}", ex.Message);
            throw;
        }
    }
}
