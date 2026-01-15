using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Contratos;
using Reportes.Dominio.Entidades;
using Reportes.Dominio.Repositorios;

namespace Reportes.Infraestructura.Repositorios;

/// <summary>
/// Implementación in-memory del repositorio de ExportJob
/// En producción, reemplazar por implementación con base de datos (SQL Server, Cosmos DB, etc.)
/// </summary>
public class ExportJobRepositorio : IExportJobRepositorio
{
    private readonly Dictionary<string, ExportJob> _jobs = new();
    private readonly object _lock = new();
    private readonly ILogger<ExportJobRepositorio> _logger;

    public ExportJobRepositorio(ILogger<ExportJobRepositorio> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<ExportJob> CrearAsync(ExportJob job, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _jobs[job.Id] = job;
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Job de exportación creado: {JobId}, Estado: {Estado}", job.Id, job.Estado);
            }
        }
        return Task.FromResult(job);
    }

    public Task<ExportJob?> ObtenerPorIdAsync(string jobId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _jobs.TryGetValue(jobId, out var job);
            return Task.FromResult(job);
        }
    }

    public Task ActualizarAsync(ExportJob job, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_jobs.ContainsKey(job.Id))
            {
                _jobs[job.Id] = job;
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Job de exportación actualizado: {JobId}, Estado: {Estado}, Progreso: {Progreso}%", 
                        job.Id, job.Estado, job.Progreso);
                }
            }
        }
        return Task.CompletedTask;
    }

    public Task<List<ExportJob>> ObtenerJobsPendientesAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var jobs = _jobs.Values
                .Where(j => j.Estado == EstadoExportJob.EnCola || j.Estado == EstadoExportJob.Procesando)
                .OrderBy(j => j.FechaCreacion)
                .ToList();
            return Task.FromResult(jobs);
        }
    }

    public Task EliminarJobsAntiguosAsync(int diasRetencion, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var fechaLimite = DateTime.UtcNow.AddDays(-diasRetencion);
            var jobsAEliminar = _jobs.Values
                .Where(j => j.FechaCreacion < fechaLimite)
                .Select(j => j.Id)
                .ToList();

            var cantidadEliminados = jobsAEliminar.Count;
            
            foreach (var jobId in jobsAEliminar)
            {
                _jobs.Remove(jobId);
            }

            if (cantidadEliminados > 0)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Eliminados {Cantidad} jobs antiguos (más de {Dias} días)", 
                        cantidadEliminados, diasRetencion);
                }
            }
        }
        return Task.CompletedTask;
    }
}