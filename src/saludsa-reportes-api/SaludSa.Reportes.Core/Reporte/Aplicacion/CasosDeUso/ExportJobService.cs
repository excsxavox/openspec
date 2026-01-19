using System.Text.Json;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Entidades;
using Reportes.Dominio.Repositorios;

namespace Reportes.Aplicacion.CasosDeUso;

/// <summary>
/// Servicio para gestionar jobs de exportación asíncrona
/// </summary>
public class ExportJobService
{
    private readonly IExportJobRepositorio _jobRepositorio;
    private readonly ILogger<ExportJobService> _logger;

    public ExportJobService(
        IExportJobRepositorio jobRepositorio,
        ILogger<ExportJobService> logger)
    {
        _jobRepositorio = jobRepositorio ?? throw new ArgumentNullException(nameof(jobRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Crea un nuevo job de exportación
    /// </summary>
    public async Task<CrearExportJobResponse> CrearJobAsync(
        CrearExportJobRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = new ExportJob
        {
            Id = Guid.NewGuid().ToString(),
            TipoReporte = request.TipoReporte,
            TipoExportacion = request.TipoExportacion,
            NombreReporte = request.NombreReporte,
            NombreArchivo = request.NombreArchivo,
            FiltrosJson = request.Filtros.GetRawText(),
            SponsorId = request.SponsorId,
            ColumnMappingsJson = request.ColumnMappings != null 
                ? JsonSerializer.Serialize(request.ColumnMappings) 
                : null,
            Estado = EstadoExportJob.EnCola,
            FechaCreacion = DateTime.UtcNow,
            Progreso = 0
        };

        await _jobRepositorio.CrearAsync(job, cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Job de exportación creado: {JobId}, Tipo: {TipoReporte}", 
                job.Id, job.TipoReporte);
        }

        return new CrearExportJobResponse(
            JobId: job.Id,
            Estado: job.Estado,
            FechaCreacion: job.FechaCreacion,
            UrlEstado: $"/api/reportes/v1/export-jobs/{job.Id}"
        );
    }

    /// <summary>
    /// Obtiene el estado de un job
    /// </summary>
    public async Task<EstadoExportJobResponse?> ObtenerEstadoAsync(
        string jobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepositorio.ObtenerPorIdAsync(jobId, cancellationToken);
        
        if (job == null)
        {
            return null;
        }

        return new EstadoExportJobResponse(
            JobId: job.Id,
            Estado: job.Estado,
            FechaCreacion: job.FechaCreacion,
            FechaInicio: job.FechaInicio,
            FechaFinalizacion: job.FechaFinalizacion,
            Progreso: job.Progreso,
            Mensaje: job.Mensaje,
            UrlDescarga: job.UrlDescarga,
            TamañoBytes: job.TamañoBytes,
            NombreArchivo: job.NombreArchivoGenerado
        );
    }
}