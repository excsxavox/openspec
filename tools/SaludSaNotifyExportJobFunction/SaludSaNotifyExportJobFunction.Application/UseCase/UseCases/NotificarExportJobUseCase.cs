using Microsoft.Extensions.Logging;
using SaludSa.NotifyExportJobFunction.Domain.Entities;
using SaludSa.NotifyExportJobFunction.Domain.Ports;

namespace SaludSa.NotifyExportJobFunction.Application.UseCases;

/// <summary>
/// Caso de uso para notificar eventos de export jobs al Realtime Gateway
/// </summary>
public class NotificarExportJobUseCase
{
    private readonly IRealtimeGatewayPort _realtimeGateway;
    private readonly ILogger<NotificarExportJobUseCase> _logger;

    public NotificarExportJobUseCase(
        IRealtimeGatewayPort realtimeGateway,
        ILogger<NotificarExportJobUseCase> logger)
    {
        _realtimeGateway = realtimeGateway ?? throw new ArgumentNullException(nameof(realtimeGateway));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task HandleAsync(ExportJobEvent evento, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Procesando evento de export job: Tipo={TipoEvento}, JobId={JobId}", 
                evento.TipoEvento, evento.JobId);

            await _realtimeGateway.NotificarAsync(evento, cancellationToken);

            _logger.LogInformation("Notificación enviada exitosamente: JobId={JobId}, Tipo={TipoEvento}", 
                evento.JobId, evento.TipoEvento);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar notificación: JobId={JobId}, Tipo={TipoEvento}", 
                evento.JobId, evento.TipoEvento);
            throw;
        }
    }
}