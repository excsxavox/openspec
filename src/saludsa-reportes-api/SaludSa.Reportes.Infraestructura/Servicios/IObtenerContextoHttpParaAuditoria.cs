using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Puerto para obtener datos de contexto HTTP utilizados en auditoría (usuario e IP del cliente).
/// </summary>
public interface IObtenerContextoHttpParaAuditoria
{
    /// <summary>
    /// Obtiene la IP del cliente para auditoría desde la conexión.
    /// Cuando la app está detrás de proxy, configurar ForwardedHeaders para que RemoteIpAddress refleje la IP real.
    /// </summary>
    /// <param name="context">Contexto HTTP de la petición.</param>
    /// <returns>IP del cliente o null si no está disponible.</returns>
    string? ObtenerIpCliente(HttpContext? context);

    /// <summary>
    /// Obtiene el usuario para auditoría desde varios claims del JWT (documento H1-RVD: "qué usuario generó el reporte").
    /// Orden: name (nombre completo), ClaimTypes.Name, Identity.Name, Email, preferred_username, unique_name, sub.
    /// Se prioriza el nombre completo para que aparezca en el nombre del archivo exportado.
    /// </summary>
    /// <param name="user">Principal de claims del usuario.</param>
    /// <returns>Identificador del usuario o null si no está disponible.</returns>
    string? ObtenerUsuarioAuditoria(ClaimsPrincipal? user);
}
