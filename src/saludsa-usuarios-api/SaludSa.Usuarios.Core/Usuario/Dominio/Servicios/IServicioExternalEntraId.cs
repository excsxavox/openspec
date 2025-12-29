namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para integración con Microsoft Entra External ID (Azure AD B2C)
/// </summary>
public interface IServicioExternalEntraId
{
    /// <summary>
    /// Crea una invitación para un usuario externo en Entra External ID
    /// </summary>
    /// <param name="email">Correo electrónico del usuario</param>
    /// <param name="nombreCompleto">Nombre completo del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>ID del usuario invitado en Entra External ID, o null si falla</returns>
    Task<string?> CrearInvitacionAsync(
        string email,
        string nombreCompleto,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si un usuario existe en Entra External ID
    /// </summary>
    /// <param name="email">Correo electrónico del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si el usuario existe, False en caso contrario</returns>
    Task<bool> UsuarioExisteAsync(
        string email,
        CancellationToken cancellationToken = default);
}

