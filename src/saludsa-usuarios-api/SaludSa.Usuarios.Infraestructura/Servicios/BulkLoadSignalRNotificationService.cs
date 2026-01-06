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
        string estado,
        int progreso,
        int totalFilas,
        int filasExitosas,
        int filasConErrores,
        string? mensaje = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _hubContext.Clients.Group($"bulk-load-job-{jobId}").SendAsync("JobProgresoActualizado", new
            {
                jobId,
                estado,
                progreso,
                totalFilas,
                filasExitosas,
                filasConErrores,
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

            _logger.LogInformation("Notificación de completado enviada: JobId={JobId}, Exitosas={Exitosas}, Errores={Errores}", 
                jobId, filasExitosas, filasConErrores);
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
            throw;
        }
    }
}

