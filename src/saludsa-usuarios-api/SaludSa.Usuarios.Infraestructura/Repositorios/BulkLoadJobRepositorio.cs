using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación in-memory del repositorio de BulkLoadJob
/// En producción, reemplazar por implementación con base de datos
/// </summary>
public class BulkLoadJobRepositorio : IBulkLoadJobRepositorio
{
    private readonly Dictionary<string, BulkLoadJob> _jobs = new();
    private readonly object _lock = new();
    private readonly ILogger<BulkLoadJobRepositorio> _logger;

    public BulkLoadJobRepositorio(ILogger<BulkLoadJobRepositorio> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<BulkLoadJob> CrearAsync(BulkLoadJob job, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _jobs[job.Id] = job;
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Job de carga masiva creado: {JobId}, Estado: {Estado}", job.Id, job.Estado);
            }
        }
        return Task.FromResult(job);
    }

    public Task<BulkLoadJob?> ObtenerPorIdAsync(string jobId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _jobs.TryGetValue(jobId, out var job);
            return Task.FromResult(job);
        }
    }

    public Task ActualizarAsync(BulkLoadJob job, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_jobs.TryGetValue(job.Id, out _))
            {
                _jobs[job.Id] = job;
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Job de carga masiva actualizado: {JobId}, Estado: {Estado}, Progreso: {Progreso}%", 
                        job.Id, job.Estado, job.Progreso);
                }
            }
        }
        return Task.CompletedTask;
    }

    public Task<List<BulkLoadJob>> ObtenerJobsPendientesAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var jobs = _jobs.Values
                .Where(j => j.Estado == EstadoBulkLoadJob.EnCola || j.Estado == EstadoBulkLoadJob.Procesando)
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

            foreach (var jobId in jobsAEliminar)
            {
                _jobs.Remove(jobId);
            }
        }
        return Task.CompletedTask;
    }
}