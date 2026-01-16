using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;

namespace Reportes.Api.PuntosFinales.Internal;

[ApiController]
[Route("internal/realtime/exports")]
// Opcional: agregar autenticación interna (API Key, etc.)
public class RealtimeController : ControllerBase
{
    private readonly IRealtimeNotificationService _notificationService;
    private readonly ILogger<RealtimeController> _logger;

    public RealtimeController(
        IRealtimeNotificationService notificationService,
        ILogger<RealtimeController> logger)
    {
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpPost("notify")]
    public async Task<IActionResult> Notificar([FromBody] ExportJobNotificationDto notification)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Notificación recibida: JobId={JobId}, Tipo={TipoEvento}",
                    notification.JobId, notification.TipoEvento);
            }

            switch (notification.TipoEvento.ToLower())
            {
                case "progreso":
                    await _notificationService.NotificarProgresoAsync(
                        notification.JobId,
                        notification.Estado ?? "Procesando",
                        notification.Progreso ?? 0,
                        notification.Mensaje);
                    break;

                case "completado":
                    if (string.IsNullOrEmpty(notification.UrlDescarga))
                    {
                        return BadRequest(new { error = "UrlDescarga es requerida para eventos de completado" });
                    }
                    await _notificationService.NotificarCompletadoAsync(
                        notification.JobId,
                        notification.UrlDescarga,
                        notification.NombreArchivo ?? "archivo.xlsx",
                        notification.TamañoBytes ?? 0);
                    break;

                case "fallido":
                    await _notificationService.NotificarFallidoAsync(
                        notification.JobId,
                        notification.Mensaje ?? "Error desconocido");
                    break;

                default:
                    _logger.LogWarning("Tipo de evento no reconocido: {TipoEvento}", notification.TipoEvento);
                    return BadRequest(new { error = $"Tipo de evento no reconocido: {notification.TipoEvento}" });
            }

            return Ok(new { mensaje = "Notificación enviada exitosamente" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar notificación: JobId={JobId}", notification.JobId);
            return StatusCode(500, new { error = "Error al procesar notificación" });
        }
    }
}