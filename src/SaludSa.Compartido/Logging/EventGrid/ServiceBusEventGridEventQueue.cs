using Azure.Messaging.EventGrid;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Envía eventos de auditoría y logs a la cola de Service Bus "auditoria-eventos".
/// Si no hay connection string configurado, no hace nada (no bloquea ni lanza). Si el envío falla, se registra y no se propaga.
/// </summary>
public sealed class ServiceBusEventGridEventQueue : IEventGridEventQueue
{
    private const string DefaultQueueName = "auditoria-eventos";
    private const string ClaveQueueName = "QueueName";

    private readonly ServiceBusSender? _sender;
    private readonly ILoggerPort? _loggerEventGrid;

    public ServiceBusEventGridEventQueue(
        IConfiguration configuration,
        ILoggerPort? loggerEventGrid = null)
    {
        _loggerEventGrid = loggerEventGrid;

        var connectionString = configuration["ServiceBus:Auditoria:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            _sender = null;
            return;
        }

        var queueName = configuration["ServiceBus:AuditoriaQueue"]
            ?? configuration["Logging:EventGrid:ServiceBusQueue"]
            ?? DefaultQueueName;

        var client = new ServiceBusClient(connectionString);
        _sender = client.CreateSender(queueName);

        loggerEventGrid?.Info("[EventGrid] Auditoría y logs se envían a Service Bus cola", new Dictionary<string, string> { { ClaveQueueName, queueName } });
    }

    public async ValueTask EnqueueAsync(EventGridEvent eventGridEvent, CancellationToken cancellationToken = default)
    {
        if (_sender == null)
            throw new InvalidOperationException("Service Bus no configurado; el fallback enviará directo a Event Grid.");

        var body = eventGridEvent.Data?.ToString() ?? "{}";

        var message = new ServiceBusMessage(body)
        {
            MessageId = Guid.NewGuid().ToString(),
            Subject = eventGridEvent.Subject,
            ApplicationProperties =
            {
                { "EventType", eventGridEvent.EventType },
                { "DataVersion", eventGridEvent.DataVersion ?? "1.0" }
            }
        };

        try
        {
            await _sender.SendMessageAsync(message, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _loggerEventGrid?.Error("Error al enviar a Service Bus; fallback enviará a Event Grid", ex, new Dictionary<string, string>
            {
                { "Subject", eventGridEvent.Subject ?? "" },
                { "EventType", eventGridEvent.EventType ?? "" }
            });
            throw;
        }
    }
}
