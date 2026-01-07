using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto para notificaciones en tiempo real de carga masiva
/// </summary>
public interface IRealtimeNotificationService
{
    /// <summary>
    /// Notifica el progreso de un job de carga masiva
    /// </summary>
    Task NotificarProgresoAsync(
        string jobId,
        string estado,
        int progreso,
        int totalFilas,
        int filasExitosas,
        int filasConErrores,
        string? mensaje = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Notifica que un job de carga masiva ha sido completado
    /// </summary>
    Task NotificarCompletadoAsync(
        string jobId,
        int totalFilas,
        int filasExitosas,
        int filasConErrores,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Notifica que un job de carga masiva ha fallado
    /// </summary>
    Task NotificarFallidoAsync(
        string jobId,
        string mensajeError,
        List<ErrorValidacionDto>? errores = null,
        CancellationToken cancellationToken = default);
}

