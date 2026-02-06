using Azure.Messaging.EventGrid;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Worker que lee eventos de la cola y los envía a Event Grid por lotes (SendEventsAsync)
/// para reducir llamadas HTTP y no consumir todos los recursos de Azure.
/// </summary>
public sealed class EventGridBatchSenderHostedService : BackgroundService
{
    private const int DefaultBatchSize = 50;
    private const int DefaultFlushIntervalMs = 5000;

    private readonly EventGridPublisherClient _client;
    private readonly EventGridEventQueue _queue;
    private readonly ILogger<EventGridBatchSenderHostedService>? _logger;
    private readonly int _batchSize;
    private readonly int _flushIntervalMs;

    public EventGridBatchSenderHostedService(
        EventGridPublisherClient client,
        EventGridEventQueue queue,
        ILogger<EventGridBatchSenderHostedService>? logger = null,
        int? batchSize = null,
        int? flushIntervalMs = null)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
        _logger = logger;
        _batchSize = batchSize ?? DefaultBatchSize;
        _flushIntervalMs = flushIntervalMs ?? DefaultFlushIntervalMs;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var batch = new List<EventGridEvent>(_batchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            batch.Clear();
            var deadline = DateTime.UtcNow.AddMilliseconds(_flushIntervalMs);

            try
            {
                await LlenarLoteHastaTamanoOFechaAsync(batch, deadline, stoppingToken);

                if (batch.Count > 0)
                    await EnviarLoteConLogAsync(batch, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error al enviar lote de {Count} eventos a Event Grid", batch.Count);
            }
        }

        await EnviarLoteFinalAlDetenerAsync(batch);
    }

    private async Task LlenarLoteHastaTamanoOFechaAsync(
        List<EventGridEvent> batch,
        DateTime deadline,
        CancellationToken stoppingToken)
    {
        while (batch.Count < _batchSize && DateTime.UtcNow < deadline)
        {
            if (_queue.Reader.TryRead(out var evt))
            {
                batch.Add(evt);
                continue;
            }

            try
            {
                await Task.Delay(50, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }
    }

    private async Task EnviarLoteConLogAsync(List<EventGridEvent> batch, CancellationToken stoppingToken)
    {
        await _client.SendEventsAsync(batch, stoppingToken);
        if (_logger?.IsEnabled(LogLevel.Debug) == true)
            _logger.LogDebug("Event Grid: enviado lote de {Count} eventos", batch.Count);
    }

    private async Task EnviarLoteFinalAlDetenerAsync(List<EventGridEvent> batch)
    {
        while (_queue.Reader.TryRead(out var evt))
            batch.Add(evt);
        if (batch.Count == 0)
            return;

        try
        {
            await _client.SendEventsAsync(batch, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error al enviar último lote al detener");
        }
    }
}
