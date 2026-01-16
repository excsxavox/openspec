using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de notificaciones en tiempo real usando SignalR
/// </summary>
public class BulkLoadSignalRNotificationService : IRealtimeNotificationService
{
    private readonly IHubContext<BulkLoadJobHub> _hubContext;
    private readonly ILogger<BulkLoadSignalRNotificationService> _logger;

    public BulkLoadSignalRNotificationService(
        IHubContext<BulkLoadJobHub> hubContext,
        ILogger<BulkLoadSignalRNotificationService> logger)
    {
        _hubContext = hubContext ?? throw new ArgumentNullException(nameof(hubContext));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task NotificarProgresoAsync(
        string jobId,
        BulkLoadProgresoDto progreso,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _hubContext.Clients.Group($"bulk-load-job-{jobId}").SendAsync("JobProgresoActualizado", new
            {
                jobId,
                estado = progreso.Estado,
                progreso = progreso.Progreso,
                totalFilas = progreso.TotalFilas,
                filasExitosas = progreso.FilasExitosas,
                filasConErrores = progreso.FilasConErrores,
                mensaje = progreso.Mensaje
            }, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Notificación de progreso enviada: JobId={JobId}, Progreso={Progreso}%", jobId, progreso.Progreso);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar notificación de progreso: {JobId}", jobId);
            throw new InvalidOperationException($"Error al enviar notificación de progreso para job '{jobId}'. Estado: {progreso.Estado}, Progreso: {progreso.Progreso}%. Ver excepción interna para más detalles.", ex);
        }
    }

    public async Task NotificarCompletadoAsync(
        string jobId,
        int totalFilas,
        int filasExitosas,
        int filasConErrores,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _hubContext.Clients.Group($"bulk-load-job-{jobId}").SendAsync("JobCompletado", new
            {
                jobId,
                totalFilas,
                filasExitosas,
                filasConErrores
            }, cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Notificación de completado enviada: JobId={JobId}", jobId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar notificación de completado: {JobId}", jobId);
            throw new InvalidOperationException($"Error al enviar notificación de completado para job '{jobId}'. TotalFilas: {totalFilas}, FilasExitosas: {filasExitosas}, FilasConErrores: {filasConErrores}. Ver excepción interna para más detalles.", ex);
        }
    }

    public async Task NotificarFallidoAsync(
        string jobId,
        string mensajeError,
        List<ErrorValidacionDto>? errores = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _hubContext.Clients.Group($"bulk-load-job-{jobId}").SendAsync("JobFallido", new
            {
                jobId,
                mensaje = mensajeError,
                errores
            }, cancellationToken);

            _logger.LogWarning("Notificación de fallo enviada: JobId={JobId}, Error={Error}", jobId, mensajeError);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar notificación de fallo: {JobId}", jobId);
            throw new InvalidOperationException($"Error al enviar notificación de fallo para job '{jobId}'. MensajeError: {mensajeError}. Ver excepción interna para más detalles.", ex);
        }
    }
}

