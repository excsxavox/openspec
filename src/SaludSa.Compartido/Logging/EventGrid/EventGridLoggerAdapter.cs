using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using SaludSa.Compartido.Logging.Abstractions;
using System.Linq;
using System.Text.Json;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Adaptador de logging que encola eventos para envío por lotes a Event Grid (no bloquea ni hace una HTTP por evento).
/// </summary>
public class EventGridLoggerAdapter : ILoggerPort
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly IEventGridEventQueue _queue;
    private readonly string _servicioOrigen;
    private readonly IHttpContextAccessor? _httpContextAccessor;

    public EventGridLoggerAdapter(
        IEventGridEventQueue queue,
        string servicioOrigen,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
        _servicioOrigen = servicioOrigen ?? throw new ArgumentNullException(nameof(servicioOrigen));
        _httpContextAccessor = httpContextAccessor;
    }

    public void Info(string message) => Info(message, null);
    
    public void Info(string message, Dictionary<string, string>? propiedades)
    {
        _ = PublicarLogAsync("INFO", message, null, propiedades);
    }

    public void Error(string message, Exception? ex) => Error(message, ex, null);
    
    public void Error(string message, Exception? ex, Dictionary<string, string>? propiedades)
    {
        _ = PublicarLogAsync("ERROR", message, ex, propiedades);
    }

    public void Warning(string message) => Warning(message, new Dictionary<string, string>());
    
    public void Warning(string message, Dictionary<string, string> propiedades)
    {
        _ = PublicarLogAsync("WARNING", message, null, propiedades);
    }

    public void Debug(string message) => Debug(message, new Dictionary<string, string>());
    
    public void Debug(string message, Dictionary<string, string> propiedades)
    {
        _ = PublicarLogAsync("DEBUG", message, null, propiedades);
    }

    private async Task PublicarLogAsync(string nivel, string mensaje, Exception? excepcion, Dictionary<string, string>? propiedades)
    {
        try
        {
            var evento = new LogEvento
            {
                TipoEvento = "log.operacional",
                ServicioOrigen = _servicioOrigen,
                CorrelacionId = ObtenerCorrelacionId(),
                FechaEvento = DateTime.UtcNow,
                Nivel = nivel,
                Mensaje = mensaje,
                Excepcion = excepcion?.Message,
                StackTrace = excepcion?.StackTrace,
                Propiedades = propiedades,
                Usuario = ObtenerUsuario(),
                IpCliente = ObtenerIpCliente()
            };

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
            try
            {
                var errorEvento = new LogEvento
                {
                    TipoEvento = "log.operacional",
                    ServicioOrigen = _servicioOrigen,
                    CorrelacionId = ObtenerCorrelacionId(),
                    FechaEvento = DateTime.UtcNow,
                    Nivel = "ERROR",
                    Mensaje = $"Error al encolar log a Event Grid. Nivel original: {nivel}",
                    Excepcion = ex.Message,
                    StackTrace = ex.StackTrace,
                    Propiedades = new Dictionary<string, string>
                    {
                        { "MensajeOriginal", mensaje },
                        { "NivelOriginal", nivel }
                    },
                    Usuario = ObtenerUsuario(),
                    IpCliente = ObtenerIpCliente()
                };

                var errorJsonData = JsonSerializer.Serialize(errorEvento, JsonOptions);

                var errorEventGridEvent = new EventGridEvent(
                    subject: $"/microservicio/{_servicioOrigen}",
                    eventType: errorEvento.TipoEvento,
                    data: BinaryData.FromString(errorJsonData),
                    dataVersion: "1.0"
                );

                await _queue.EnqueueAsync(errorEventGridEvent);
            }
            catch
            {
                // Silenciar para evitar bucles
            }
        }
    }

    private string ObtenerCorrelacionId() =>
        _httpContextAccessor?.HttpContext?.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString();

    private string? ObtenerUsuario() =>
        _httpContextAccessor?.HttpContext?.User?.Identity?.Name;

    private string? ObtenerIpCliente() =>
        _httpContextAccessor?.HttpContext?.Connection?.RemoteIpAddress?.ToString();
}

