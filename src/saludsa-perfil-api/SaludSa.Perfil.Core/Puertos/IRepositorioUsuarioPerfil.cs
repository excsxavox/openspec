using SaludSa.Perfil.Core.Dominio.Entidades;

namespace SaludSa.Perfil.Core.Puertos;

/// <summary>
/// Puerto para acceder a los perfiles de usuario
/// </summary>
public interface IRepositorioUsuarioPerfil
{
    /// <summary>
    /// Obtiene el perfil activo y vigente de un usuario con sus componentes asignados
    /// </summary>
    Task<PerfilUsuario?> ObtenerPerfilActivoPorUsuarioAsync(
        Guid idUsuario, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los perfiles asignados a un usuario
    /// </summary>
    Task<List<PerfilUsuario>> ObtenerPerfilesPorUsuarioAsync(
        Guid idUsuario, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una nueva asignación de perfil
    /// </summary>
    Task<PerfilUsuario> CrearAsync(
        PerfilUsuario usuarioPerfil, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza el perfil asignado a un usuario (desactiva el anterior y crea uno nuevo)
    /// </summary>
    Task ActualizarPerfilUsuarioAsync(
        Guid idUsuario,
        Guid idPerfil,
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asigna un perfil a un usuario (desactiva perfiles anteriores si existen y crea uno nuevo)
    /// </summary>
    Task AsignarPerfilAUsuarioAsync(
        Guid idUsuario,
        Guid idPerfil,
        Guid idCompania,
        CancellationToken cancellationToken = default);
}

