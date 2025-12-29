using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Core.Puertos.Salida;

/// <summary>
/// Puerto de salida para acceso a datos de permisos
/// </summary>
public interface IPermisoRepositorio
{
    /// <summary>
    /// Obtiene un permiso por su ID
    /// </summary>
    Task<Permiso?> ObtenerPorIdAsync(
        Guid idPermiso,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene permisos por sus IDs
    /// </summary>
    Task<IEnumerable<Permiso>> ObtenerPorIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los permisos activos
    /// </summary>
    Task<IEnumerable<Permiso>> ObtenerTodosActivosAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene permisos por código de recurso
    /// </summary>
    Task<IEnumerable<Permiso>> ObtenerPorCodigoRecursoAsync(
        string codigoRecurso,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo permiso
    /// </summary>
    Task<Permiso> CrearAsync(
        Permiso permiso,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un permiso existente
    /// </summary>
    Task ActualizarAsync(
        Permiso permiso,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe un permiso con el mismo código de recurso y acción
    /// </summary>
    Task<bool> ExistePorCodigoRecursoYAccionAsync(
        string codigoRecurso,
        string codigoAccion,
        CancellationToken cancellationToken = default);
}

