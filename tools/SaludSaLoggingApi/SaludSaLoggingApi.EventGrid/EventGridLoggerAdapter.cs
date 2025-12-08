using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using SaludSa.LoggingApi.Abstractions;
using System.Text.Json;

namespace SaludSa.LoggingApi.EventGrid;

/// <summary>
/// Adaptador de logging que publica eventos a Azure Event Grid.
/// Permite logging asíncrono y desacoplado de la aplicación.
/// </summary>
public class EventGridLoggerAdapter : ILoggerPort
{
    private readonly EventGridPublisherClient _eventGridClient;
    private readonly string _servicioOrigen;
    private readonly IHttpContextAccessor? _httpContextAccessor;

    public EventGridLoggerAdapter(
        EventGridPublisherClient eventGridClient,
        string servicioOrigen,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _eventGridClient = eventGridClient ?? throw new ArgumentNullException(nameof(eventGridClient));
        _servicioOrigen = servicioOrigen ?? throw new ArgumentNullException(nameof(servicioOrigen));
        _httpContextAccessor = httpContextAccessor;
    }

    public void Info(string message) => Info(message, null);
    
    public void Info(string message, Dictionary<string, string>? propiedades = null)
    {
        _ = PublicarLogAsync("INFO", message, null, propiedades).ContinueWith(t =>
        {
            if (t.IsFaulted)
            {
                // Log silencioso del error - no queremos bloquear la aplicación
                // En producción, considerar enviar a un log de errores alternativo
            }
        }, TaskContinuationOptions.OnlyOnFaulted);
    }

    public void Error(string message, Exception? ex = null) => Error(message, ex, null);
    
    public void Error(string message, Exception? ex = null, Dictionary<string, string>? propiedades = null)
    {
        _ = PublicarLogAsync("ERROR", message, ex, propiedades).ContinueWith(t =>
        {
            if (t.IsFaulted)
            {
                // Log silencioso del error
            }
        }, TaskContinuationOptions.OnlyOnFaulted);
    }

    public void Warning(string message, Dictionary<string, string>? propiedades = null)
    {
        _ = PublicarLogAsync("WARNING", message, null, propiedades).ContinueWith(t =>
        {
            if (t.IsFaulted) { }
        }, TaskContinuationOptions.OnlyOnFaulted);
    }

    public void Debug(string message, Dictionary<string, string>? propiedades = null)
    {
        _ = PublicarLogAsync("DEBUG", message, null, propiedades).ContinueWith(t =>
        {
            if (t.IsFaulted) { }
        }, TaskContinuationOptions.OnlyOnFaulted);
    }

    private async Task PublicarLogAsync(
        string nivel,
        string mensaje,
        Exception? excepcion,
        Dictionary<string, string>? propiedades)
    {
        try
        {
            var correlacionId = ObtenerCorrelacionId();
            var usuario = ObtenerUsuario();
            var ipCliente = ObtenerIpCliente();

            var evento = new LogEvento
            {
                TipoEvento = "log.operacional",
                ServicioOrigen = _servicioOrigen,
                CorrelacionId = correlacionId,
                FechaEvento = DateTime.UtcNow,
                Nivel = nivel,
                Mensaje = mensaje,
                Excepcion = excepcion?.Message,
                StackTrace = excepcion?.StackTrace,
                Propiedades = propiedades,
                Usuario = usuario,
                IpCliente = ipCliente
            };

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
        catch
        {
            // Fallo silencioso - no queremos que un error en logging afecte la aplicación
            // En producción, considerar un mecanismo de fallback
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

