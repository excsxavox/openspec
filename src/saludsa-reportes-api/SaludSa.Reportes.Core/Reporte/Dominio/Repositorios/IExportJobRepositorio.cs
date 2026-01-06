using Reportes.Dominio.Entidades;

namespace Reportes.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestionar jobs de exportación
/// </summary>
public interface IExportJobRepositorio
{
    /// <summary>
    /// Crea un nuevo job de exportación
    /// </summary>
    Task<ExportJob> CrearAsync(ExportJob job, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un job por su ID
    /// </summary>
    Task<ExportJob?> ObtenerPorIdAsync(string jobId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza el estado y progreso de un job
    /// </summary>
    Task ActualizarAsync(ExportJob job, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los jobs en estado "EnCola" o "Procesando"
    /// </summary>
    Task<List<ExportJob>> ObtenerJobsPendientesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina jobs antiguos (más de X días)
    /// </summary>
    Task EliminarJobsAntiguosAsync(int diasRetencion, CancellationToken cancellationToken = default);
}