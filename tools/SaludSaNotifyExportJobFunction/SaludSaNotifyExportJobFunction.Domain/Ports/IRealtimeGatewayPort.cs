using SaludSa.NotifyExportJobFunction.Domain.Entities;

namespace SaludSa.NotifyExportJobFunction.Domain.Ports;

/// <summary>
/// Puerto para comunicarse con el Realtime Gateway
/// </summary>
public interface IRealtimeGatewayPort
{
    /// <summary>
    /// Envía una notificación al Realtime Gateway
    /// </summary>
    Task NotificarAsync(ExportJobEvent evento, CancellationToken cancellationToken = default);
}