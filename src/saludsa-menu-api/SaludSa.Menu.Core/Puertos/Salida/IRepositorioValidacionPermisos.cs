using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Core.Puertos.Salida;

/// <summary>
/// Puerto de salida para validación de permisos de acceso a APIs
/// </summary>
public interface IRepositorioValidacionPermisos
{
    /// <summary>
    /// Obtiene un permiso que coincide con la ruta API para los ComponentesUI del usuario.
    /// La consulta sigue la cadena: UsuarioPerfil → Perfil → PerfilComponenteUI → ComponenteUI → ComponenteUiPermiso → Permiso
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="rutaApi">Ruta API a validar (ej: "/api/usuarios/v1/crear")</param>
    /// <param name="metodoHttp">Método HTTP de la petición (GET, POST, PUT, DELETE, etc.)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Permiso encontrado que coincide con la ruta API, o null si no tiene permiso</returns>
    Task<Permiso?> ObtenerPermisoPorRutaAsync(
        Guid idUsuario,
        string rutaApi,
        string metodoHttp,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los permisos del usuario asociados a sus ComponentesUI.
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de permisos del usuario</returns>
    Task<IEnumerable<Permiso>> ObtenerPermisosUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default);
}
