using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using SaludSa.LoggingApi.Abstractions;
using System.Text.Json;

namespace SaludSa.LoggingApi.EventGrid;

/// <summary>
/// Adaptador de auditoría que publica eventos a Azure Event Grid.
/// Permite auditoría asíncrona y desacoplada de la aplicación.
/// Este adaptador está en el NuGet para que sea reutilizable por todos los microservicios.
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

    /// <summary>
    /// Registra un evento de auditoría de forma asíncrona (fire-and-forget).
    /// No bloquea la ejecución de la aplicación.
    /// </summary>
    public Task RegistrarEventoAsync<T>(T evento) where T : AuditoriaEventoBase
    {
        // Ejecutar de forma asíncrona sin bloquear
        _ = PublicarEventoAsync(evento).ContinueWith(t =>
        {
            if (t.IsFaulted)
            {
                // Log silencioso del error - no queremos bloquear la aplicación
                _logger?.LogError(t.Exception, 
                    "Error al publicar evento de auditoría de tipo {TipoEvento}", 
                    evento.TipoEvento);
            }
        }, TaskContinuationOptions.OnlyOnFaulted);

        return Task.CompletedTask;
    }

    private async Task PublicarEventoAsync<T>(T evento) where T : AuditoriaEventoBase
    {
        try
        {
            // Asegurar que los campos comunes estén completos
            if (string.IsNullOrEmpty(evento.CorrelacionId))
            {
                evento.CorrelacionId = ObtenerCorrelacionId();
            }

            if (string.IsNullOrEmpty(evento.ServicioOrigen))
            {
                evento.ServicioOrigen = _servicioOrigen;
            }

            if (evento.FechaEvento == default)
            {
                evento.FechaEvento = DateTime.UtcNow;
            }

            if (string.IsNullOrEmpty(evento.Usuario))
            {
                evento.Usuario = ObtenerUsuario();
            }

            if (string.IsNullOrEmpty(evento.IpCliente))
            {
                evento.IpCliente = ObtenerIpCliente();
            }

            // Serializar el evento a JSON
            var jsonData = JsonSerializer.Serialize(evento, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false
            });

            // Crear CloudEvent
            var cloudEvent = new Azure.Messaging.CloudEvent(
                source: $"/microservicio/{_servicioOrigen}",
                type: evento.TipoEvento,
                data: BinaryData.FromString(jsonData),
                dataContentType: "application/json"
            );

            // Publicar a Event Grid
            await _eventGridClient.SendEventAsync(cloudEvent);
        }
        catch (Exception ex)
        {
            // Fallo silencioso - no queremos que un error en auditoría afecte la aplicación
            _logger?.LogError(ex, 
                "Error al publicar evento de auditoría de tipo {TipoEvento}", 
                evento.TipoEvento);
            throw;
        }
    }

    private string ObtenerCorrelacionId()
    {
        var correlacionId = _httpContextAccessor?.HttpContext?.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        return correlacionId ?? Guid.NewGuid().ToString();
    }

    private string? ObtenerUsuario()
    {
        return _httpContextAccessor?.HttpContext?.User?.Identity?.Name;
    }

    private string? ObtenerIpCliente()
    {
        return _httpContextAccessor?.HttpContext?.Connection?.RemoteIpAddress?.ToString();
    }
}

