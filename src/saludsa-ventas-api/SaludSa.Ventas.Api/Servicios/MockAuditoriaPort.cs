using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Ventas.Api.Servicios;

/// <summary>
/// Implementación mock de IAuditoriaPort para desarrollo cuando EventGrid no está configurado
/// </summary>
public class MockAuditoriaPort : IAuditoriaPort
{
    private readonly ILogger _logger;

    public MockAuditoriaPort(ILogger logger)
    {
        _logger = logger;
    }

    public Task RegistrarEventoAsync<T>(T evento) where T : AuditoriaEventoBase
    {
        _logger.LogInformation(
            "[MOCK AUDITORIA] Evento registrado: Tipo={TipoEvento}, Usuario={Usuario}, Fecha={FechaEvento}",
            evento.TipoEvento,
            evento.Usuario,
            evento.FechaEvento);
        return Task.CompletedTask;
    }
}

