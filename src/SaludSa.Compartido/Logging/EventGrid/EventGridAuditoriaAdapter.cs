using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Adaptador de auditoría que encola eventos para envío por lotes a Event Grid (no bloquea ni hace una HTTP por evento).
/// </summary>
public class EventGridAuditoriaAdapter : IAuditoriaPort
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private const string ClaveTipoEvento = "TipoEvento";

    private readonly IEventGridEventQueue _queue;
    private readonly string _servicioOrigen;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly ILoggerPort? _loggerEventGrid;

    public EventGridAuditoriaAdapter(
        IEventGridEventQueue queue,
        string servicioOrigen,
        ILoggerPort? loggerEventGrid = null,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
        _servicioOrigen = servicioOrigen ?? throw new ArgumentNullException(nameof(servicioOrigen));
        _httpContextAccessor = httpContextAccessor;
        _loggerEventGrid = loggerEventGrid;
    }

    public async Task RegistrarEventoAsync<T>(T evento) where T : AuditoriaEventoBase
    {
        try
        {
            if (string.IsNullOrEmpty(evento.CorrelacionId))
                evento.CorrelacionId = ObtenerCorrelacionId();
            if (string.IsNullOrEmpty(evento.ServicioOrigen))
                evento.ServicioOrigen = _servicioOrigen;
            if (evento.FechaEvento == default)
                evento.FechaEvento = DateTime.UtcNow;
            if (string.IsNullOrEmpty(evento.Usuario))
                evento.Usuario = ObtenerUsuario();
            if (string.IsNullOrEmpty(evento.IpCliente))
                evento.IpCliente = ObtenerIpCliente();
            if (!evento.IdCompania.HasValue)
                evento.IdCompania = _httpContextAccessor?.HttpContext?.User?.ObtenerIdCompania();

            var jsonData = JsonSerializer.Serialize(evento, JsonOptions);

            var eventGridEvent = new EventGridEvent(
                subject: $"/microservicio/{_servicioOrigen}",
                eventType: evento.TipoEvento,
                data: BinaryData.FromString(jsonData),
                dataVersion: "1.0"
            );

            await _queue.EnqueueAsync(eventGridEvent);
        }
        catch (Exception ex)
        {
            var tipoEvento = evento?.TipoEvento ?? "desconocido";
            _loggerEventGrid?.Error("Error al encolar evento de auditoría de tipo", ex, new Dictionary<string, string> 
            { 
                { ClaveTipoEvento, tipoEvento },
                { "StackTrace", ex.StackTrace ?? "N/A" },
                { "TipoExcepcion", ex.GetType().Name },
                { "QueueTipo", _queue?.GetType().Name ?? "null" }
            });
        }
    }

    private string ObtenerCorrelacionId() =>
        _httpContextAccessor?.HttpContext?.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString();

    private string? ObtenerUsuario() =>
        _httpContextAccessor?.HttpContext?.User?.Identity?.Name;

    private string? ObtenerIpCliente() =>
        _httpContextAccessor?.HttpContext?.Connection?.RemoteIpAddress?.ToString();
}

