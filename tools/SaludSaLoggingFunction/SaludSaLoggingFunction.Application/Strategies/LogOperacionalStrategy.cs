using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.EventGrid;
using SaludSa.LoggingFunction.Application.Contratos;
using SaludSa.LoggingFunction.Application.Ports;
using SaludSa.LoggingFunction.Domain.Constantes;

namespace SaludSa.LoggingFunction.Application.Strategies;

/// <summary>
/// Estrategia que procesa eventos de tipo log.operacional.
/// </summary>
public class LogOperacionalStrategy : IProcesarEventoLogStrategy
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };
    private readonly ILogger<LogOperacionalStrategy> _logger;

    /// <summary>
    /// Inicializa la estrategia de log operacional.
    /// </summary>
    /// <param name="logger">Logger para errores de deserialización.</param>
    public LogOperacionalStrategy(ILogger<LogOperacionalStrategy> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public string EventType => ConstantesProcesamientoLog.EVENT_TYPE_LOG_OPERACIONAL;

    /// <inheritdoc />
    public async Task ProcesarAsync(
        ProcesarEventoLogEntrada entrada,
        IProcesarLogUseCase useCase,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(entrada.DataJson))
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError("Payload vacío para log.operacional. EventId={EventId}", entrada.EventId);
            }
            return;
        }

        LogEvento? logEvento;
        try
        {
            logEvento = JsonSerializer.Deserialize<LogEvento>(entrada.DataJson, JsonOptions);
        }
        catch (JsonException ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al deserializar log.operacional. EventId={EventId}", entrada.EventId);
            }
            return;
        }

        if (logEvento == null)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError("No se pudo deserializar log.operacional. EventId={EventId}, Data={Data}", entrada.EventId, entrada.DataJson);
            }
            return;
        }

        if (string.IsNullOrEmpty(logEvento.CorrelacionId))
            logEvento.CorrelacionId = entrada.EventId;
        if (logEvento.FechaEvento == default)
            logEvento.FechaEvento = entrada.EventTimeUtc;

        await useCase.HandleAsync(logEvento);
    }
}
