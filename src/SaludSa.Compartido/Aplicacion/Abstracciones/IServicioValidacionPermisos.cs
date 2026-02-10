using SaludSa.Compartido.Aplicacion.DTOs;

namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Puerto para validar permisos de acceso a APIs.
/// Implementado por servicios que consultan permisos vía gRPC o cache.
/// </summary>
public interface IServicioValidacionPermisos
{
    /// <summary>
    /// Valida si un usuario tiene permiso para acceder a una ruta API específica.
    /// </summary>
    /// <param name="idUsuario">ID del usuario a validar</param>
    /// <param name="rutaApi">Ruta API a validar (ej: "/api/usuarios/v1/crear")</param>
    /// <param name="metodoHttp">Método HTTP (GET, POST, PUT, DELETE, etc.)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado de la validación con información del permiso si existe</returns>
    Task<ResultadoValidacionPermiso> ValidarPermisoAsync(
        Guid idUsuario,
        string rutaApi,
        string metodoHttp,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los permisos de un usuario.
    /// Útil para precargar cache o obtener lista completa de permisos.
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de permisos del usuario</returns>
    Task<IEnumerable<PermisoDto>> ObtenerPermisosUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default);
}
