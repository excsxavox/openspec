using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Reportes.Aplicacion.Puertos;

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
        // Incluye claims adicionales para compatibilidad con diferentes proveedores de identidad.
        // Se rechazan placeholders genéricos como "usuario" o "user" que no identifican al usuario real.
        var value = ObtenerValorValido(user.FindFirst("name")?.Value)
            ?? ObtenerValorValido(user.FindFirst(ClaimTypes.Name)?.Value)
            ?? ObtenerValorValido(user.FindFirst("display_name")?.Value)
            ?? ObtenerValorValido(CombinarNombreYApellido(user))
            ?? ObtenerValorValido(user.Identity?.Name)
            ?? ObtenerValorValido(user.FindFirst(ClaimTypes.Email)?.Value)
            ?? ObtenerValorValido(user.FindFirst("preferred_username")?.Value)
            ?? ObtenerValorValido(user.FindFirst("unique_name")?.Value)
            ?? ObtenerValorValido(user.FindFirst(ClaimTypes.NameIdentifier)?.Value)
            ?? ObtenerValorValido(user.FindFirst("sub")?.Value);

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static readonly HashSet<string> PlaceholdersRechazados = new(StringComparer.OrdinalIgnoreCase)
    {
        "usuario", "user", "anon", "anonymous", "default", "system", "unknown", "n/a", "na"
    };

    /// <summary>
    /// Rechaza placeholders genéricos que no identifican al usuario (ej. "usuario", "user", "anon").
    /// </summary>
    private static string? ObtenerValorValido(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var normalizado = value.Trim();
        if (PlaceholdersRechazados.Contains(normalizado))
            return null;
        return value;
    }

    private static string? CombinarNombreYApellido(ClaimsPrincipal user)
    {
        var nombre = user.FindFirst("given_name")?.Value ?? user.FindFirst(ClaimTypes.GivenName)?.Value;
        var apellido = user.FindFirst("family_name")?.Value ?? user.FindFirst(ClaimTypes.Surname)?.Value;
        if (string.IsNullOrWhiteSpace(nombre) && string.IsNullOrWhiteSpace(apellido))
            return null;
        return string.Join(" ", new[] { nombre, apellido }.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()));
    }
}
