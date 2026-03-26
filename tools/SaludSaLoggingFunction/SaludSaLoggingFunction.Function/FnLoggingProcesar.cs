using Azure.Messaging.EventGrid;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SaludSa.LoggingFunction.Application.Contratos;
using SaludSa.LoggingFunction.Application.Ports;

namespace SaludSa.LoggingFunction.Function;

/// <summary>
/// Adaptador de entrada (Azure Function) que recibe eventos de Event Grid y los delega al puerto de aplicación.
/// No contiene lógica por tipo de evento: solo traduce el evento de infraestructura al contrato y llama al caso de uso.
/// </summary>
public class FnLoggingProcesar
{
    private readonly ILogger<FnLoggingProcesar> _logger;
    private readonly IProcesarEventoLogCasoDeUso _procesarEventoLogCasoDeUso;

    /// <summary>
    /// Inicializa la función inyectando el puerto de entrada del caso de uso.
    /// </summary>
    /// <param name="logger">Logger para errores de infraestructura.</param>
    /// <param name="procesarEventoLogCasoDeUso">Puerto de entrada: procesa el evento según su tipo vía estrategias.</param>
    public FnLoggingProcesar(
        ILogger<FnLoggingProcesar> logger,
        IProcesarEventoLogCasoDeUso procesarEventoLogCasoDeUso)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _procesarEventoLogCasoDeUso = procesarEventoLogCasoDeUso ?? throw new ArgumentNullException(nameof(procesarEventoLogCasoDeUso));
    }

    /// <summary>
    /// Procesa un evento de Event Grid: adapta a contrato de aplicación y delega en el caso de uso.
    /// </summary>
    /// <param name="eventGridEvent">Evento recibido del trigger de Event Grid.</param>
    /// <returns>Tarea que finaliza cuando el evento se ha procesado o ignorado.</returns>
    [Function("FnLoggingProcesar")]
    public async Task Run([EventGridTrigger] EventGridEvent eventGridEvent)
    {
        try
        {
            var entrada = new ProcesarEventoLogEntrada
            {
                EventType = eventGridEvent.EventType ?? string.Empty,
                DataJson = eventGridEvent.Data?.ToString(),
                EventId = eventGridEvent.Id ?? string.Empty,
                EventTimeUtc = eventGridEvent.EventTime.UtcDateTime
            };

            await _procesarEventoLogCasoDeUso.ProcesarAsync(entrada);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex,
                    "Error al procesar evento de Event Grid. EventType={EventType}, EventId={EventId}",
                    eventGridEvent.EventType, eventGridEvent.Id);
            }
        }
    }
}
