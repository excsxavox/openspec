using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestionar jobs de carga masiva
/// </summary>
public interface IBulkLoadJobRepositorio
{
    /// <summary>
    /// Crea un nuevo job de carga masiva
    /// </summary>
    Task<BulkLoadJob> CrearAsync(BulkLoadJob job, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un job por su ID
    /// </summary>
    Task<BulkLoadJob?> ObtenerPorIdAsync(string jobId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza el estado y progreso de un job
    /// </summary>
    Task ActualizarAsync(BulkLoadJob job, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los jobs en estado "EnCola" o "Procesando"
    /// </summary>
    Task<List<BulkLoadJob>> ObtenerJobsPendientesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina jobs antiguos (más de X días)
    /// </summary>
    Task EliminarJobsAntiguosAsync(int diasRetencion, CancellationToken cancellationToken = default);
}