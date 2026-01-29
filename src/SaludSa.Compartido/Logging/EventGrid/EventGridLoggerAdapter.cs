using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using SaludSa.Compartido.Logging.Abstractions;
using System.Linq;
using System.Text.Json;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Adaptador de logging que publica eventos a Azure Event Grid.
/// </summary>
public class EventGridLoggerAdapter : ILoggerPort
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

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
            // Intentar enviar el error de publicación a Event Grid
            try
            {
                var errorEvento = new LogEvento
                {
                    TipoEvento = "log.operacional",
                    ServicioOrigen = _servicioOrigen,
                    CorrelacionId = ObtenerCorrelacionId(),
                    FechaEvento = DateTime.UtcNow,
                    Nivel = "ERROR",
                    Mensaje = $"Error al publicar log a Event Grid. Nivel original: {nivel}",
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

                var errorCloudEvent = new Azure.Messaging.CloudEvent(
                    source: $"/microservicio/{_servicioOrigen}",
                    type: errorEvento.TipoEvento,
                    data: BinaryData.FromString(errorJsonData),
                    dataContentType: "application/json"
                );

                await _eventGridClient.SendEventAsync(errorCloudEvent);
            }
            catch
            {
                // Si también falla la publicación del error, silenciar para evitar bucles infinitos
                // No lanzar excepción para que el flujo continúe normalmente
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

