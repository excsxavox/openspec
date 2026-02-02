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

    /// <summary>
    /// Inicializa el repositorio con el logger.
    /// </summary>
    public ExportJobRepositorio(ILogger<ExportJobRepositorio> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Registra un nuevo job de exportación en memoria.
    /// </summary>
    /// <param name="job">Job a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>El job creado</returns>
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

    /// <summary>
    /// Obtiene un job por identificador.
    /// </summary>
    /// <param name="jobId">Identificador del job</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>El job si existe; null en caso contrario</returns>
    public Task<ExportJob?> ObtenerPorIdAsync(string jobId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _jobs.TryGetValue(jobId, out var job);
            return Task.FromResult(job);
        }
    }

    /// <summary>
    /// Actualiza el estado de un job existente en memoria.
    /// </summary>
    /// <param name="job">Job con el estado actualizado</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public Task ActualizarAsync(ExportJob job, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_jobs.TryGetValue(job.Id, out _))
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

    /// <summary>
    /// Obtiene los jobs en cola o en procesamiento, ordenados por fecha de creación.
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de jobs pendientes</returns>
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

    /// <summary>
    /// Elimina los jobs cuya fecha de creación sea anterior a los días de retención indicados.
    /// </summary>
    /// <param name="diasRetencion">Días a conservar; los más antiguos se eliminan</param>
    /// <param name="cancellationToken">Token de cancelación</param>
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

            if (cantidadEliminados > 0 && _logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Eliminados {Cantidad} jobs antiguos (más de {Dias} días)", 
                    cantidadEliminados, diasRetencion);
            }
        }
        return Task.CompletedTask;
    }
}