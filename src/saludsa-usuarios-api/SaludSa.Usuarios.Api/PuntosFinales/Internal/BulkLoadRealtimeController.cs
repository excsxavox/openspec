using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

namespace SaludSa.Usuarios.Api.PuntosFinales.Internal;

[ApiController]
[Route("internal/realtime/bulk-load")]
// Opcional: agregar autenticación interna (API Key, etc.)
public class BulkLoadRealtimeController : ControllerBase
{
    private readonly IRealtimeNotificationService _notificationService;
    private readonly ILogger<BulkLoadRealtimeController> _logger;

    /// <summary>
    /// Constructor del controlador de notificaciones en tiempo real para carga masiva
    /// </summary>
    /// <param name="notificationService">Servicio de notificaciones en tiempo real</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public BulkLoadRealtimeController(
        IRealtimeNotificationService notificationService,
        ILogger<BulkLoadRealtimeController> logger)
    {
        _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpPost("notify")]
    public async Task<IActionResult> Notificar([FromBody] BulkLoadJobNotificationDto notification)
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
                        new BulkLoadProgresoDto(
                            Estado: notification.Estado ?? "Procesando",
                            Progreso: notification.Progreso ?? 0,
                            TotalFilas: notification.TotalFilas ?? 0,
                            FilasExitosas: notification.FilasExitosas ?? 0,
                            FilasConErrores: notification.FilasConErrores ?? 0,
                            Mensaje: notification.Mensaje));
                    break;

                case "completado":
                    await _notificationService.NotificarCompletadoAsync(
                        notification.JobId,
                        notification.TotalFilas ?? 0,
                        notification.FilasExitosas ?? 0,
                        notification.FilasConErrores ?? 0);
                    break;

                case "fallido":
                    await _notificationService.NotificarFallidoAsync(
                        notification.JobId,
                        notification.Mensaje ?? "Error desconocido",
                        notification.Errores);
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

