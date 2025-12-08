using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.LoggingFunction.Application.UseCases;
using System.Text.Json;
using Azure.Messaging.EventGrid;

namespace SaludSa.LoggingFunction.Function;

/// <summary>
/// Azure Function que procesa eventos de logging desde Event Grid.
/// Recibe eventos tipo "log.operacional" y los procesa.
/// </summary>
public class FnLoggingProcesar
{
    private readonly ILogger<FnLoggingProcesar> _logger;
    private readonly ProcesarLogUseCase _procesarLogUseCase;

    public FnLoggingProcesar(ILogger<FnLoggingProcesar> logger, ProcesarLogUseCase procesarLogUseCase)
    {
        _logger = logger;
        _procesarLogUseCase = procesarLogUseCase;
    }

    [Function("FnLoggingProcesar")]
    public async Task Run([EventGridTrigger] EventGridEvent eventGridEvent)
    {
        _logger.LogInformation("Evento de Event Grid recibido para logging: {EventType} {EventId}", 
            eventGridEvent.EventType, eventGridEvent.Id);

        try
        {
            // EventGridEvent.Data es BinaryData, necesitamos deserializarlo
            var logEvent = eventGridEvent.Data.ToObjectFromJson<LogEvento>(
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

            if (logEvent == null)
            {
                _logger.LogError("No se pudo deserializar el evento de log. Data: {EventData}", 
                    eventGridEvent.Data.ToString());
                return;
            }

            // Asegurarse de que los campos del CloudEvent se propaguen
            if (string.IsNullOrEmpty(logEvent.CorrelacionId))
            {
                logEvent.CorrelacionId = eventGridEvent.Id;
            }
            
            if (logEvent.FechaEvento == default)
            {
                logEvent.FechaEvento = eventGridEvent.EventTime.UtcDateTime;
            }

            await _procesarLogUseCase.HandleAsync(logEvent);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error de deserialización JSON para evento de log. Data: {EventData}", 
                eventGridEvent.Data.ToString());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar evento de log desde Event Grid. EventId: {EventId}", 
                eventGridEvent.Id);
        }
    }
}


