namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Puerto para obtener el nombre del perfil activo de un usuario (vía gRPC Perfil).
/// Usado por auditorías y otros microservicios que necesitan registrar el perfil del usuario.
/// </summary>
public interface IObtenerNombrePerfilPorUsuario
{
    /// <summary>
    /// Obtiene el nombre del perfil activo y vigente del usuario.
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Nombre del perfil o null si no tiene perfil activo o hay error</returns>
    Task<string?> ObtenerNombrePerfilAsync(Guid idUsuario, CancellationToken cancellationToken = default);
}
