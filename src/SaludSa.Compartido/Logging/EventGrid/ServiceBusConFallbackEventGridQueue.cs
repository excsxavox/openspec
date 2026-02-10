using Azure.Messaging.EventGrid;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Intenta enviar primero a Service Bus; si falla o no está configurado, encola en la cola en memoria para envío directo a Event Grid por lotes.
/// Aplica a todos los micros que usan AgregarLoggingEventGrid.
/// </summary>
public sealed class ServiceBusConFallbackEventGridQueue : IEventGridEventQueue
{
    private readonly ServiceBusEventGridEventQueue _serviceBusQueue;
    private readonly EventGridEventQueue _eventGridEventQueue;

    public ServiceBusConFallbackEventGridQueue(
        ServiceBusEventGridEventQueue serviceBusQueue,
        EventGridEventQueue eventGridEventQueue)
    {
        _serviceBusQueue = serviceBusQueue ?? throw new ArgumentNullException(nameof(serviceBusQueue));
        _eventGridEventQueue = eventGridEventQueue ?? throw new ArgumentNullException(nameof(eventGridEventQueue));
    }

    public async ValueTask EnqueueAsync(EventGridEvent eventGridEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            await _serviceBusQueue.EnqueueAsync(eventGridEvent, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            await _eventGridEventQueue.EnqueueAsync(eventGridEvent, cancellationToken).ConfigureAwait(false);
        }
    }
}
