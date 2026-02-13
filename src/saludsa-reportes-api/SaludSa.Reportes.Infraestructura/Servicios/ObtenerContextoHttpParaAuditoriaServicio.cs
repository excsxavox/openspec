using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Implementación que obtiene usuario e IP del cliente desde el contexto HTTP para auditoría.
/// </summary>
public sealed class ObtenerContextoHttpParaAuditoriaServicio : IObtenerContextoHttpParaAuditoria
{
    /// <inheritdoc />
    public string? ObtenerIpCliente(HttpContext? context)
    {
        if (context?.Connection == null)
            return null;

        return context.Connection.RemoteIpAddress?.ToString();
    }

    /// <inheritdoc />
    public string? ObtenerUsuarioAuditoria(ClaimsPrincipal? user)
    {
        if (user == null)
            return null;

        // Prioridad: nombre completo (para mostrar en archivos/auditoría), luego email, identificadores
        var value = user.FindFirst("name")?.Value
            ?? user.FindFirst(ClaimTypes.Name)?.Value
            ?? user.Identity?.Name
            ?? user.FindFirst(ClaimTypes.Email)?.Value
            ?? user.FindFirst("preferred_username")?.Value
            ?? user.FindFirst("unique_name")?.Value
            ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? user.FindFirst("sub")?.Value;

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
