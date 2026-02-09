using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación de IAuditoriaPort que no hace nada. Se usa cuando EventGrid no está configurado para que la API pueda arrancar.
/// </summary>
public class AuditoriaPortNoOp : IAuditoriaPort
{
    /// <inheritdoc />
    public Task RegistrarEventoAsync<T>(T evento) where T : AuditoriaEventoBase => Task.CompletedTask;
}
