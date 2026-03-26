namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Puerto para invalidar cache de permisos cuando cambian los datos relacionados
/// </summary>
public interface IServicioInvalidacionPermisos
{
    /// <summary>
    /// Invalida todos los permisos de un usuario específico
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task InvalidarPermisosUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Invalida los permisos de todos los usuarios que tienen un perfil específico
    /// </summary>
    /// <param name="idPerfil">ID del perfil</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task InvalidarPermisosPerfilAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Invalida los permisos relacionados con un ComponenteUI específico
    /// Esto afecta a todos los usuarios que tienen ese componente en su perfil
    /// </summary>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task InvalidarPermisosComponenteUIAsync(
        Guid idComponenteUI,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Invalida los permisos relacionados con un Permiso específico
    /// Esto afecta a todos los usuarios que tienen ese permiso a través de sus ComponentesUI
    /// </summary>
    /// <param name="idPermiso">ID del permiso</param>
    /// <param name="rutaApi">Ruta API del permiso (opcional, para invalidación más específica)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task InvalidarPermisosPermisoAsync(
        Guid idPermiso,
        string? rutaApi = null,
        CancellationToken cancellationToken = default);
}
