using SaludSa.Compartido.Aplicacion.DTOs;

namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Puerto para cache de resultados de validación de permisos.
/// Implementado por servicios que usan Redis u otro mecanismo de cache.
/// </summary>
public interface IServicioCachePermisos
{
    /// <summary>
    /// Obtiene el resultado de validación de permiso desde el cache.
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="rutaApi">Ruta API a validar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado del cache si existe, null si no está cacheado</returns>
    Task<ResultadoPermisoCache?> ObtenerPermisoAsync(
        Guid idUsuario,
        string rutaApi,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el resultado de validación de permiso en el cache.
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="rutaApi">Ruta API validada</param>
    /// <param name="resultado">Resultado de la validación</param>
    /// <param name="ttl">Tiempo de vida del cache (opcional, usa valor por defecto si no se especifica)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task GuardarPermisoAsync(
        Guid idUsuario,
        string rutaApi,
        ResultadoValidacionPermiso resultado,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Invalida todos los permisos cacheados de un usuario.
    /// Útil cuando se actualizan los permisos del usuario o su perfil.
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task InvalidarPermisosUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Invalida un permiso específico cacheado de un usuario.
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="rutaApi">Ruta API a invalidar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task InvalidarPermisoEspecificoAsync(
        Guid idUsuario,
        string rutaApi,
        CancellationToken cancellationToken = default);
}
