using Azure.Messaging.EventGrid;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Envía eventos de auditoría y logs a la cola de Service Bus "auditoria-eventos".
/// La conexión al bus se obtiene vía Key Vault (ServiceBus:ConnectionString).
/// La Function se dispara con trigger sobre esta cola y persiste en Table Storage.
/// </summary>
public sealed class ServiceBusEventGridEventQueue : IEventGridEventQueue
{
    private const string DefaultQueueName = "auditoria-eventos";

    private readonly ServiceBusSender _sender;
    private readonly ILogger<ServiceBusEventGridEventQueue>? _logger;

    public ServiceBusEventGridEventQueue(
        IConfiguration configuration,
        ILogger<ServiceBusEventGridEventQueue>? logger = null)
    {
        _logger = logger;

        var connectionString = configuration["ServiceBus:Auditoria:ConnectionString"]
            ?? throw new InvalidOperationException(
                "ServiceBus:Auditoria:ConnectionString no está configurado. Configure el secreto en Key Vault (ServiceBus--Auditoria--ConnectionString) o en appsettings.");

        var queueName = configuration["ServiceBus:AuditoriaQueue"]
            ?? configuration["Logging:EventGrid:ServiceBusQueue"]
            ?? DefaultQueueName;

        var client = new ServiceBusClient(connectionString);
        _sender = client.CreateSender(queueName);

        _logger?.LogInformation(
            "[EventGrid] Auditoría y logs se envían a Service Bus cola: {QueueName}",
            queueName);
    }

    public async ValueTask EnqueueAsync(EventGridEvent eventGridEvent, CancellationToken cancellationToken = default)
    {
        var body = eventGridEvent.Data?.ToString() ?? "{}";

        var message = new ServiceBusMessage(body)
        {
            Subject = eventGridEvent.Subject,
            ApplicationProperties =
            {
                { "EventType", eventGridEvent.EventType },
                { "DataVersion", eventGridEvent.DataVersion ?? "1.0" }
            }
        };

        await _sender.SendMessageAsync(message, cancellationToken).ConfigureAwait(false);
    }
}
