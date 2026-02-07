using System.Threading.Channels;
using Azure.Messaging.EventGrid;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Cola en memoria (Channel) para eventos de Event Grid. Un único consumidor los envía por lotes.
/// </summary>
public sealed class EventGridEventQueue : IEventGridEventQueue
{
    private readonly Channel<EventGridEvent> _channel;

    public EventGridEventQueue()
    {
        _channel = Channel.CreateUnbounded<EventGridEvent>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });
    }

    /// <summary>
    /// Para el worker: lee eventos hasta completar un lote o timeout. No bloquea indefinidamente.
    /// </summary>
    internal ChannelReader<EventGridEvent> Reader => _channel.Reader;

    public ValueTask EnqueueAsync(EventGridEvent eventGridEvent, CancellationToken cancellationToken = default)
    {
        return _channel.Writer.WriteAsync(eventGridEvent, cancellationToken);
    }
}
