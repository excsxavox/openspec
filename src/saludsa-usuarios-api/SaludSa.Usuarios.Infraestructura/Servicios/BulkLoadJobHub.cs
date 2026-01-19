using Microsoft.AspNetCore.SignalR;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// Hub de SignalR para notificaciones de carga masiva de usuarios
/// </summary>
public class BulkLoadJobHub : Hub
{
    /// <summary>
    /// Permite a un cliente suscribirse a actualizaciones de un job específico
    /// </summary>
    public async Task SuscribirJob(string jobId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"bulk-load-job-{jobId}");
    }

    /// <summary>
    /// Permite a un cliente desuscribirse de un job
    /// </summary>
    public async Task DesuscribirJob(string jobId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"bulk-load-job-{jobId}");
    }
}

