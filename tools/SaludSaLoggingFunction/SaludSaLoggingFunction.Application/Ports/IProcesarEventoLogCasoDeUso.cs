using SaludSa.LoggingFunction.Application.Contratos;

namespace SaludSa.LoggingFunction.Application.Ports;

/// <summary>
/// Puerto de entrada del caso de uso que procesa un evento de Event Grid.
/// La Function (adaptador) solo invoca este puerto; la lógica por tipo de evento se delega en estrategias.
/// </summary>
public interface IProcesarEventoLogCasoDeUso
{
    /// <summary>
    /// Procesa un evento de logging/auditoría según su tipo, usando la estrategia correspondiente.
    /// </summary>
    /// <param name="entrada">Datos del evento (tipo, payload JSON, id, fecha).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task ProcesarAsync(ProcesarEventoLogEntrada entrada, CancellationToken cancellationToken = default);
}
