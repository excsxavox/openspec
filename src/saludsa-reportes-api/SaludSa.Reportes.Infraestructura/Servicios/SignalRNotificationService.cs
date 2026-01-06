using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de notificaciones en tiempo real usando SignalR
/// </summary>
public class SignalRNotificationService : IRealtimeNotificationService
{
    private readonly IHubContext<ExportJobHub> _hubContext;
    private readonly ILogger<SignalRNotificationService> _logger;

    public SignalRNotificationService(
        IHubContext<ExportJobHub> hubContext,
        ILogger<SignalRNotificationService> logger)
    {
        _hubContext = hubContext ?? throw new ArgumentNullException(nameof(hubContext));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task NotificarProgresoAsync(
        string jobId,
        string estado,
        int progreso,
        string? mensaje = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _hubContext.Clients.Group($"job-{jobId}").SendAsync("JobProgresoActualizado", new
            {
                jobId,
                estado,
                progreso,
                mensaje
            }, cancellationToken);

            _logger.LogDebug("Notificación de progreso enviada: JobId={JobId}, Progreso={Progreso}%", jobId, progreso);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar notificación de progreso: {JobId}", jobId);
            throw;
        }
    }

    public async Task NotificarCompletadoAsync(
        string jobId,
        string urlDescarga,
        string nombreArchivo,
        long tamañoBytes,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _hubContext.Clients.Group($"job-{jobId}").SendAsync("JobCompletado", new
            {
                jobId,
                urlDescarga,
                nombreArchivo,
                tamañoBytes
            }, cancellationToken);

            _logger.LogInformation("Notificación de completado enviada: JobId={JobId}, Archivo={NombreArchivo}", jobId, nombreArchivo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar notificación de completado: {JobId}", jobId);
            throw;
        }
    }

    public async Task NotificarFallidoAsync(
        string jobId,
        string mensajeError,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _hubContext.Clients.Group($"job-{jobId}").SendAsync("JobFallido", new
            {
                jobId,
                mensaje = mensajeError
            }, cancellationToken);

            _logger.LogWarning("Notificación de fallo enviada: JobId={JobId}, Error={Error}", jobId, mensajeError);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar notificación de fallo: {JobId}", jobId);
            throw;
        }
    }
}