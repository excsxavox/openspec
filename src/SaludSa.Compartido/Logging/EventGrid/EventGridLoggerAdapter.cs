using Azure.Messaging.EventGrid;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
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
    private readonly ILogger<EventGridLoggerAdapter>? _logger;

    public EventGridLoggerAdapter(
        EventGridPublisherClient eventGridClient,
        string servicioOrigen,
        IHttpContextAccessor? httpContextAccessor = null,
        ILogger<EventGridLoggerAdapter>? logger = null)
    {
        _eventGridClient = eventGridClient ?? throw new ArgumentNullException(nameof(eventGridClient));
        _servicioOrigen = servicioOrigen ?? throw new ArgumentNullException(nameof(servicioOrigen));
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public void Info(string message) => Info(message, null);
    
    public void Info(string message, Dictionary<string, string>? propiedades)
    {
        // Escribir también a la consola para debugging
        if (_logger?.IsEnabled(LogLevel.Information) == true)
        {
            var propiedadesStr = propiedades != null && propiedades.Count > 0
                ? $" | {string.Join(", ", propiedades.Select(kvp => $"{kvp.Key}={kvp.Value}"))}"
                : "";
            _logger.LogInformation("[INFO] {Message}{Propiedades}", message, propiedadesStr);
        }
        
        _ = PublicarLogAsync("INFO", message, null, propiedades).ContinueWith(t =>
        {
            if (t.IsFaulted)
            {
                _logger?.LogError(t.Exception, "Error publicando log INFO a Event Grid");
            }
        }, TaskContinuationOptions.OnlyOnFaulted);
    }

    public void Error(string message, Exception? ex) => Error(message, ex, null);
    
    public void Error(string message, Exception? ex, Dictionary<string, string>? propiedades)
    {
        // Escribir también a la consola para debugging
        var propiedadesStr = propiedades != null && propiedades.Count > 0
            ? $" | {string.Join(", ", propiedades.Select(kvp => $"{kvp.Key}={kvp.Value}"))}"
            : "";
        _logger?.LogError(ex, "[ERROR] {Message}{Propiedades}", message, propiedadesStr);
        
        _ = PublicarLogAsync("ERROR", message, ex, propiedades).ContinueWith(t =>
        {
            if (t.IsFaulted)
            {
                _logger?.LogError(t.Exception, "Error publicando log ERROR a Event Grid");
            }
        }, TaskContinuationOptions.OnlyOnFaulted);
    }

    public void Warning(string message) => Warning(message, new Dictionary<string, string>());
    
    public void Warning(string message, Dictionary<string, string> propiedades)
    {
        // Escribir también a la consola para debugging
        var propiedadesStr = propiedades != null && propiedades.Count > 0
            ? $" | {string.Join(", ", propiedades.Select(kvp => $"{kvp.Key}={kvp.Value}"))}"
            : "";
        _logger?.LogWarning("[WARNING] {Message}{Propiedades}", message, propiedadesStr);
        
        _ = PublicarLogAsync("WARNING", message, null, propiedades).ContinueWith(t =>
        {
            if (t.IsFaulted)
            {
                _logger?.LogError(t.Exception, "Error publicando log WARNING a Event Grid");
            }
        }, TaskContinuationOptions.OnlyOnFaulted);
    }

    public void Debug(string message) => Debug(message, new Dictionary<string, string>());
    
    public void Debug(string message, Dictionary<string, string> propiedades)
    {
        // Escribir también a la consola para debugging
        if (_logger?.IsEnabled(LogLevel.Debug) == true)
        {
            var propiedadesStr = propiedades != null && propiedades.Count > 0
                ? $" | {string.Join(", ", propiedades.Select(kvp => $"{kvp.Key}={kvp.Value}"))}"
                : "";
            _logger.LogDebug("[DEBUG] {Message}{Propiedades}", message, propiedadesStr);
        }
        
        _ = PublicarLogAsync("DEBUG", message, null, propiedades).ContinueWith(t =>
        {
            if (t.IsFaulted)
            {
                _logger?.LogError(t.Exception, "Error publicando log DEBUG a Event Grid");
            }
        }, TaskContinuationOptions.OnlyOnFaulted);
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
            var nivelStr = nivel;
            _logger?.LogError(ex, "Error al publicar log a Event Grid. Nivel: {Nivel}", nivelStr);
            throw new InvalidOperationException($"Error al publicar log a Event Grid. Nivel: {nivelStr}", ex);
        }
    }

    private string ObtenerCorrelacionId() =>
        _httpContextAccessor?.HttpContext?.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString();

    private string? ObtenerUsuario() =>
        _httpContextAccessor?.HttpContext?.User?.Identity?.Name;

    private string? ObtenerIpCliente() =>
        _httpContextAccessor?.HttpContext?.Connection?.RemoteIpAddress?.ToString();
}

