namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para integración con Microsoft Entra ID (usuarios internos)
/// </summary>
public interface IServicioInternalEntraId
{
    /// <summary>
    /// Verifica si un usuario existe en Entra ID (Microsoft Graph)
    /// </summary>
    /// <param name="email">Correo electrónico del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si el usuario existe, False en caso contrario</returns>
    Task<bool> UsuarioExisteAsync(
        string email,
        CancellationToken cancellationToken = default);
}

