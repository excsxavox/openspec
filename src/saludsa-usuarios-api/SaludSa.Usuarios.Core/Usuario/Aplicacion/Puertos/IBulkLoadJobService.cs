using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de aplicación para la gestión de jobs de carga masiva de usuarios.
/// </summary>
public interface IBulkLoadJobService
{
    /// <summary>
    /// Crea un nuevo job con el archivo subido y lo encola.
    /// </summary>
    Task<CrearBulkLoadJobResponse> CrearJobConArchivoAsync(
        string nombreArchivo,
        byte[] archivoBytes,
        Guid idCompania,
        string usuarioCreacion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un job con estado de error (validaciones fallidas).
    /// </summary>
    Task<CrearBulkLoadJobResponse> CrearJobConErrorAsync(
        string mensajeError,
        string? nombreArchivo = null,
        Guid? idCompania = null,
        string usuarioCreacion = "sistema",
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el estado actual de un job.
    /// </summary>
    Task<EstadoBulkLoadJobResponse?> ObtenerEstadoAsync(
        string jobId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reenvía un job a la cola de procesamiento.
    /// </summary>
    Task<bool> ReenviarJobAsync(
        string jobId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reintenta jobs que llevan más de X minutos en cola.
    /// </summary>
    Task<int> ReintentarJobsAtascadosAsync(
        int minutosTimeout = 5,
        CancellationToken cancellationToken = default);
}
