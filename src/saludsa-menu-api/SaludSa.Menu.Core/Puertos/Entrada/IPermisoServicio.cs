using SaludSa.Menu.Core.Aplicacion.DTOs;

namespace SaludSa.Menu.Core.Puertos.Entrada;

/// <summary>
/// Puerto de entrada para operaciones con permisos
/// </summary>
public interface IPermisoServicio
{
    /// <summary>
    /// Obtiene todos los permisos activos
    /// </summary>
    Task<IEnumerable<PermisoDto>> ObtenerTodosAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un permiso por su ID
    /// </summary>
    Task<PermisoDto?> ObtenerPorIdAsync(Guid idPermiso, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene permisos por sus IDs
    /// </summary>
    Task<IEnumerable<PermisoDto>> ObtenerPorIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene permisos por código de recurso
    /// </summary>
    Task<IEnumerable<PermisoDto>> ObtenerPorCodigoRecursoAsync(string codigoRecurso, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo permiso
    /// </summary>
    Task<PermisoDto> CrearAsync(CrearPermisoDto dto, string usuarioAuditoria, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un permiso existente
    /// </summary>
    Task<PermisoDto> ActualizarAsync(Guid idPermiso, ActualizarPermisoDto dto, string usuarioAuditoria, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina un permiso (soft delete)
    /// </summary>
    Task EliminarAsync(Guid idPermiso, string usuarioAuditoria, CancellationToken cancellationToken = default);
}

