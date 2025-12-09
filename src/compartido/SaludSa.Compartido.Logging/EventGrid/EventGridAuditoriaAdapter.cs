using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Adaptador de auditoría que publica eventos a Azure Event Grid.
/// </summary>
public class EventGridAuditoriaAdapter : IAuditoriaPort
{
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
            if (t.IsFaulted)
                _logger?.LogError(t.Exception, "Error al publicar evento de auditoría de tipo {TipoEvento}", evento.TipoEvento);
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

            var jsonData = JsonSerializer.Serialize(evento, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false
            });

            var cloudEvent = new Azure.Messaging.CloudEvent(
                source: $"/microservicio/{_servicioOrigen}",
                type: evento.TipoEvento,
                data: BinaryData.FromString(jsonData),
                dataContentType: "application/json"
            );

            await _eventGridClient.SendEventAsync(cloudEvent);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error al publicar evento de auditoría de tipo {TipoEvento}", evento.TipoEvento);
            throw;
        }
    }

    private string ObtenerCorrelacionId() =>
        _httpContextAccessor?.HttpContext?.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString();

    private string? ObtenerUsuario() =>
        _httpContextAccessor?.HttpContext?.User?.Identity?.Name;

    private string? ObtenerIpCliente() =>
        _httpContextAccessor?.HttpContext?.Connection?.RemoteIpAddress?.ToString();
}

