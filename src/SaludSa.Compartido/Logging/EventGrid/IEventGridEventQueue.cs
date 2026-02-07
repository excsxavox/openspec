using Azure.Messaging.EventGrid;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Cola de eventos para envío por lotes a Event Grid (reduce llamadas HTTP y uso de recursos).
/// Los adaptadores de auditoría y logging encolan aquí; un worker envía en batch.
/// </summary>
public interface IEventGridEventQueue
{
    /// <summary>
    /// Encola un evento para envío asíncrono por lotes. No bloquea.
    /// </summary>
    ValueTask EnqueueAsync(EventGridEvent eventGridEvent, CancellationToken cancellationToken = default);
}
