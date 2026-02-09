using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Logging.EventGrid;

/// <summary>
/// Implementación de auditoría que no hace nada. Se usa cuando Event Grid / Service Bus
/// no están configurados para que la aplicación arranque sin bloquear.
/// </summary>
public sealed class NoOpAuditoriaPort : IAuditoriaPort
{
    /// <inheritdoc />
    public Task RegistrarEventoAsync<T>(T evento) where T : AuditoriaEventoBase => Task.CompletedTask;
}
