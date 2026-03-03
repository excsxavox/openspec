using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.LoggingFunction.Application.Contratos;
using SaludSa.LoggingFunction.Application.Ports;
using SaludSa.LoggingFunction.Domain.Constantes;

namespace SaludSa.LoggingFunction.Application.Strategies;

/// <summary>
/// Estrategia que procesa eventos de tipo auditoria.cambio.critico.
/// </summary>
public class AuditoriaCambioCriticoStrategy : IProcesarEventoLogStrategy
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };
    private readonly ILogger<AuditoriaCambioCriticoStrategy> _logger;

    /// <summary>
    /// Inicializa la estrategia de auditoría de cambio crítico.
    /// </summary>
    /// <param name="logger">Logger para errores de deserialización.</param>
    public AuditoriaCambioCriticoStrategy(ILogger<AuditoriaCambioCriticoStrategy> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public string EventType => ConstantesProcesamientoLog.EVENT_TYPE_AUDITORIA_CAMBIO_CRITICO;

    /// <inheritdoc />
    public async Task ProcesarAsync(
        ProcesarEventoLogEntrada entrada,
        IProcesarLogUseCase useCase,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(entrada.DataJson))
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Payload vacío para auditoria.cambio.critico, se ignora. EventId={EventId}", entrada.EventId);
            }
            return;
        }

        CambioCriticoEvento? evento;
        try
        {
            evento = JsonSerializer.Deserialize<CambioCriticoEvento>(entrada.DataJson, JsonOptions);
        }
        catch (JsonException ex)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(ex, "Error al deserializar auditoria.cambio.critico, se ignora. EventId={EventId}", entrada.EventId);
            }
            return;
        }

        if (evento == null)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("No se pudo deserializar auditoria.cambio.critico, se ignora. EventId={EventId}", entrada.EventId);
            }
            return;
        }

        NormalizarAuditoriaEvento(evento, entrada);
        await useCase.HandleAuditoriaCambioCriticoAsync(evento);
    }

    private static void NormalizarAuditoriaEvento(AuditoriaEventoBase evento, ProcesarEventoLogEntrada entrada)
    {
        if (string.IsNullOrEmpty(evento.CorrelacionId))
            evento.CorrelacionId = entrada.EventId;
        if (evento.FechaEvento == default)
            evento.FechaEvento = entrada.EventTimeUtc;
    }
}
