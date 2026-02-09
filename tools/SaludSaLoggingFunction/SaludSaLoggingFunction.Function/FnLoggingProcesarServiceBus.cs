using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.LoggingFunction.Application.UseCases;
using System.Text.Json;

namespace SaludSa.LoggingFunction.Function;

/// <summary>
/// Procesa mensajes de la cola de Service Bus "auditoria-eventos".
/// Las APIs envían auditoría y logs a esta cola (conexión vía Key Vault); aquí se persiste en Table Storage.
/// </summary>
public class FnLoggingProcesarServiceBus
{
    private readonly ILogger<FnLoggingProcesarServiceBus> _logger;
    private readonly ProcesarLogUseCase _procesarLogUseCase;

    public FnLoggingProcesarServiceBus(
        ILogger<FnLoggingProcesarServiceBus> logger,
        ProcesarLogUseCase procesarLogUseCase)
    {
        _logger = logger;
        _procesarLogUseCase = procesarLogUseCase;
    }

    [Function("FnLoggingProcesarServiceBus")]
    public async Task Run(
        [ServiceBusTrigger("auditoria-eventos", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Mensaje de Service Bus recibido: MessageId={MessageId}",
            message.MessageId);

        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var body = message.Body?.ToString() ?? "{}";

        var eventType = message.ApplicationProperties.TryGetValue("EventType", out var et)
            ? et?.ToString()
            : null;

        // Si no hay EventType en propiedades, intentar inferirlo del cuerpo del mensaje
        if (string.IsNullOrEmpty(eventType))
        {
            try
            {
                // Intentar deserializar como ReporteEvento primero
                var reporteEvent = JsonSerializer.Deserialize<ReporteEvento>(body, jsonOptions);
                if (reporteEvent != null && !string.IsNullOrEmpty(reporteEvent.TipoEvento))
                {
                    eventType = reporteEvent.TipoEvento;
                    _logger.LogInformation("EventType inferido del cuerpo del mensaje: {EventType}. MessageId={MessageId}", eventType, message.MessageId);
                }
                else
                {
                    // Intentar como LogEvento
                    var logEvent = JsonSerializer.Deserialize<LogEvento>(body, jsonOptions);
                    if (logEvent != null && !string.IsNullOrEmpty(logEvent.TipoEvento))
                    {
                        eventType = logEvent.TipoEvento;
                        _logger.LogInformation("EventType inferido del cuerpo del mensaje: {EventType}. MessageId={MessageId}", eventType, message.MessageId);
                    }
                }
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "No se pudo inferir EventType del cuerpo del mensaje. MessageId={MessageId}. Se ignora.", message.MessageId);
                return;
            }

            if (string.IsNullOrEmpty(eventType))
            {
                _logger.LogWarning("Mensaje sin EventType y no se pudo inferir del cuerpo. MessageId={MessageId}. Se ignora.", message.MessageId);
                return;
            }
        }

        try
        {
            if (string.Equals(eventType, "auditoria.reporte", StringComparison.OrdinalIgnoreCase))
            {
                var reporteEvent = JsonSerializer.Deserialize<ReporteEvento>(body, jsonOptions);
                if (reporteEvent == null)
                {
                    _logger.LogError("No se pudo deserializar auditoría.reporte. MessageId={MessageId}", message.MessageId);
                    return;
                }
                if (string.IsNullOrEmpty(reporteEvent.CorrelacionId))
                    reporteEvent.CorrelacionId = message.MessageId ?? Guid.NewGuid().ToString();
                if (reporteEvent.FechaEvento == default)
                    reporteEvent.FechaEvento = message.EnqueuedTime.UtcDateTime;

                await _procesarLogUseCase.HandleAuditoriaReporteAsync(reporteEvent);
                return;
            }

            if (string.Equals(eventType, "log.operacional", StringComparison.OrdinalIgnoreCase))
            {
                var logEvent = JsonSerializer.Deserialize<LogEvento>(body, jsonOptions);
                if (logEvent == null)
                {
                    _logger.LogError("No se pudo deserializar log.operacional. MessageId={MessageId}", message.MessageId);
                    return;
                }
                if (string.IsNullOrEmpty(logEvent.CorrelacionId))
                    logEvent.CorrelacionId = message.MessageId ?? Guid.NewGuid().ToString();
                if (logEvent.FechaEvento == default)
                    logEvent.FechaEvento = message.EnqueuedTime.UtcDateTime;

                await _procesarLogUseCase.HandleAsync(logEvent);
                return;
            }

            _logger.LogWarning("EventType no manejado: {EventType}. MessageId={MessageId}. Se ignora.", eventType, message.MessageId);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error de deserialización. EventType={EventType}, MessageId={MessageId}", eventType, message.MessageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar mensaje de Service Bus. MessageId={MessageId}, EventType={EventType}",
                message.MessageId, eventType);
        }
    }
}
