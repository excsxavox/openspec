using SaludSa.LoggingFunction.Application.Contratos;

namespace SaludSa.LoggingFunction.Application.Ports;

/// <summary>
/// Estrategia para procesar un tipo concreto de evento de Event Grid.
/// Cada implementación conoce un único EventType, deserializa el payload y delega en el caso de uso.
/// </summary>
public interface IProcesarEventoLogStrategy
{
    /// <summary>
    /// Tipo de evento que esta estrategia maneja (ej. log.operacional, auditoria.reporte).
    /// </summary>
    string EventType { get; }

    /// <summary>
    /// Procesa el evento: deserializa, normaliza campos y llama al método correspondiente del caso de uso.
    /// </summary>
    /// <param name="entrada">Entrada con EventType, DataJson, EventId y EventTimeUtc.</param>
    /// <param name="useCase">Caso de uso para delegar log/auditoría.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task ProcesarAsync(
        ProcesarEventoLogEntrada entrada,
        IProcesarLogUseCase useCase,
        CancellationToken cancellationToken = default);
}
