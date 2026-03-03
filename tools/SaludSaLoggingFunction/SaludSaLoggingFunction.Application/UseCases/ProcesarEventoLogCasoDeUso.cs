using Microsoft.Extensions.Logging;
using SaludSa.LoggingFunction.Application.Contratos;
using SaludSa.LoggingFunction.Application.Ports;

namespace SaludSa.LoggingFunction.Application.UseCases;

/// <summary>
/// Caso de uso orquestador que procesa un evento de Event Grid delegando en la estrategia que corresponda al tipo.
/// Respeta la arquitectura hexagonal: la Function solo invoca el puerto; aquí se resuelve la estrategia sin switch.
/// </summary>
public class ProcesarEventoLogCasoDeUso : IProcesarEventoLogCasoDeUso
{
    private readonly IEnumerable<IProcesarEventoLogStrategy> _strategies;
    private readonly IProcesarLogUseCase _procesarLogUseCase;
    private readonly ILogger<ProcesarEventoLogCasoDeUso> _logger;

    /// <summary>
    /// Inicializa el caso de uso con las estrategias registradas y el caso de uso de log/auditoría.
    /// </summary>
    /// <param name="strategies">Lista de estrategias (una por tipo de evento).</param>
    /// <param name="procesarLogUseCase">Caso de uso que ejecuta la lógica de log y auditoría.</param>
    /// <param name="logger">Logger para eventos no manejados y errores.</param>
    public ProcesarEventoLogCasoDeUso(
        IEnumerable<IProcesarEventoLogStrategy> strategies,
        IProcesarLogUseCase procesarLogUseCase,
        ILogger<ProcesarEventoLogCasoDeUso> logger)
    {
        _strategies = strategies ?? throw new ArgumentNullException(nameof(strategies));
        _procesarLogUseCase = procesarLogUseCase ?? throw new ArgumentNullException(nameof(procesarLogUseCase));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task ProcesarAsync(ProcesarEventoLogEntrada entrada, CancellationToken cancellationToken = default)
    {
        var strategy = _strategies.FirstOrDefault(s =>
            string.Equals(s.EventType, entrada.EventType, StringComparison.OrdinalIgnoreCase));

        if (strategy == null)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "EventType no manejado, se ignora. EventType={EventType}, EventId={EventId}",
                    entrada.EventType, entrada.EventId);
            }
            return;
        }

        await strategy.ProcesarAsync(entrada, _procesarLogUseCase, cancellationToken);
    }
}
