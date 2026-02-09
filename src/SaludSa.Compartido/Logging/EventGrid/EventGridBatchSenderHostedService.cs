using Azure.Messaging.EventGrid;
using Microsoft.Extensions.Hosting;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Worker que lee eventos de la cola y los envía a Event Grid por lotes (SendEventsAsync)
/// para reducir llamadas HTTP y no consumir todos los recursos de Azure.
/// </summary>
public sealed class EventGridBatchSenderHostedService : BackgroundService
{
    private const int DefaultBatchSize = 50;
    private const int DefaultFlushIntervalMs = 5000;
    private const string ClaveCount = "Count";

    private readonly EventGridPublisherClient _client;
    private readonly EventGridEventQueue _queue;
    private readonly ILoggerPort? _loggerEventGrid;
    private readonly int _batchSize;
    private readonly int _flushIntervalMs;

    public EventGridBatchSenderHostedService(
        EventGridPublisherClient client,
        EventGridEventQueue queue,
        ILoggerPort? loggerEventGrid = null,
        int? batchSize = null,
        int? flushIntervalMs = null)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
        _loggerEventGrid = loggerEventGrid;
        _batchSize = batchSize ?? DefaultBatchSize;
        _flushIntervalMs = flushIntervalMs ?? DefaultFlushIntervalMs;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Console.WriteLine($"[BATCH DEBUG] EventGridBatchSenderHostedService iniciado; BatchSize: {_batchSize}, FlushIntervalMs: {_flushIntervalMs}");
        var batch = new List<EventGridEvent>(_batchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            batch.Clear();
            var deadline = DateTime.UtcNow.AddMilliseconds(_flushIntervalMs);

            try
            {
                await LlenarLoteHastaTamanoOFechaAsync(batch, deadline, stoppingToken);

                if (batch.Count > 0)
                {
                    Console.WriteLine($"[BATCH DEBUG] Lote listo para enviar; Count: {batch.Count}");
                    await EnviarLoteConLogAsync(batch, stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _loggerEventGrid?.Error("Error al enviar lote de eventos a Event Grid", ex, new Dictionary<string, string> { { ClaveCount, batch.Count.ToString() } });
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

            await Task.Delay(50, stoppingToken);
        }
    }

    private async Task EnviarLoteConLogAsync(List<EventGridEvent> batch, CancellationToken stoppingToken)
    {
        try
        {
            Console.WriteLine($"[BATCH DEBUG] Enviando lote de {batch.Count} eventos a Event Grid...");
            await _client.SendEventsAsync(batch, stoppingToken);
            Console.WriteLine($"[BATCH DEBUG] Lote de {batch.Count} eventos enviado exitosamente a Event Grid");
            _loggerEventGrid?.Debug("Event Grid: enviado lote de eventos", new Dictionary<string, string> { { ClaveCount, batch.Count.ToString() } });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[BATCH DEBUG ERROR] Error al enviar lote a Event Grid; Count: {batch.Count}, Tipo: {ex.GetType().Name}, Mensaje: {ex.Message}");
            Console.WriteLine($"[BATCH DEBUG ERROR] StackTrace: {ex.StackTrace}");
            _loggerEventGrid?.Error("Event Grid: error al enviar lote (no bloqueante, worker sigue)", ex, new Dictionary<string, string> { { ClaveCount, batch.Count.ToString() } });
        }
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
            _loggerEventGrid?.Error("Error al enviar último lote al detener", ex);
        }
    }
}
