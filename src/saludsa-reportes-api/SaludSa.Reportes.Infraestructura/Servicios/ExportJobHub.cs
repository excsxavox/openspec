using Microsoft.AspNetCore.SignalR;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Hub de SignalR para notificaciones de export jobs
/// </summary>
public class ExportJobHub : Hub
{
    /// <summary>
    /// Permite a un cliente suscribirse a actualizaciones de un job específico
    /// </summary>
    public async Task SuscribirJob(string jobId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"job-{jobId}");
    }

    /// <summary>
    /// Permite a un cliente desuscribirse de un job
    /// </summary>
    public async Task DesuscribirJob(string jobId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"job-{jobId}");
    }
}