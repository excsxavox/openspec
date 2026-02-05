using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Adaptador de auditoría que publica eventos a Azure Event Grid.
/// </summary>
public class EventGridAuditoriaAdapter : IAuditoriaPort
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly EventGridPublisherClient _eventGridClient;
    private readonly string _servicioOrigen;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly ILogger<EventGridAuditoriaAdapter>? _logger;

    public EventGridAuditoriaAdapter(
        EventGridPublisherClient eventGridClient,
        string servicioOrigen,
        ILogger<EventGridAuditoriaAdapter>? logger = null,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _eventGridClient = eventGridClient ?? throw new ArgumentNullException(nameof(eventGridClient));
        _servicioOrigen = servicioOrigen ?? throw new ArgumentNullException(nameof(servicioOrigen));
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public Task RegistrarEventoAsync<T>(T evento) where T : AuditoriaEventoBase
    {
        _ = PublicarEventoAsync(evento).ContinueWith(t =>
        {
            if (t.IsFaulted && _logger != null && _logger.IsEnabled(LogLevel.Error))
            {
                var tipoEvento = evento?.TipoEvento ?? "desconocido";
                _logger.LogError(t.Exception, "Error al publicar evento de auditoría de tipo {TipoEvento}", tipoEvento);
            }
        }, TaskContinuationOptions.OnlyOnFaulted);

        return Task.CompletedTask;
    }

    private async Task PublicarEventoAsync<T>(T evento) where T : AuditoriaEventoBase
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

            await _eventGridClient.SendEventAsync(eventGridEvent);
            if (_logger != null && _logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("Evento de auditoría publicado a Event Grid: {TipoEvento}", evento.TipoEvento);
        }
        catch (Exception ex)
        {
            var tipoEvento = evento?.TipoEvento ?? "desconocido";
            if (_logger != null && _logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al publicar evento de auditoría de tipo {TipoEvento}", tipoEvento);
            }
            throw new InvalidOperationException($"Error al publicar evento de auditoría de tipo {tipoEvento}", ex);
        }
    }

    private string ObtenerCorrelacionId() =>
        _httpContextAccessor?.HttpContext?.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString();

    private string? ObtenerUsuario() =>
        _httpContextAccessor?.HttpContext?.User?.Identity?.Name;

    private string? ObtenerIpCliente() =>
        _httpContextAccessor?.HttpContext?.Connection?.RemoteIpAddress?.ToString();
}

