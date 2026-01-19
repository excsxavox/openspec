namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Servicio para enviar notificaciones en tiempo real a clientes conectados
/// </summary>
public interface IRealtimeNotificationService
{
    /// <summary>
    /// Notifica el progreso de un job de exportación
    /// </summary>
    Task NotificarProgresoAsync(
        string jobId,
        string estado,
        int progreso,
        string? mensaje = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Notifica que un job de exportación ha sido completado
    /// </summary>
    Task NotificarCompletadoAsync(
        string jobId,
        string urlDescarga,
        string nombreArchivo,
        long tamañoBytes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Notifica que un job de exportación ha fallado
    /// </summary>
    Task NotificarFallidoAsync(
        string jobId,
        string mensajeError,
        CancellationToken cancellationToken = default);
}