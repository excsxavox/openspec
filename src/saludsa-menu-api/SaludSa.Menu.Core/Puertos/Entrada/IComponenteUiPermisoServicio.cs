using SaludSa.Menu.Core.Aplicacion.DTOs;

namespace SaludSa.Menu.Core.Puertos.Entrada;

/// <summary>
/// Puerto de entrada para operaciones con relaciones ComponenteUI-Permiso
/// </summary>
public interface IComponenteUiPermisoServicio
{
    /// <summary>
    /// Obtiene los permisos de un componente UI
    /// </summary>
    Task<IEnumerable<ComponenteUiPermisoDto>> ObtenerPermisosPorComponenteAsync(
        Guid idComponenteUI, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asigna un permiso a un componente UI
    /// </summary>
    Task<ComponenteUiPermisoDto> AsignarPermisoAsync(
        Guid idComponenteUI, 
        AsignarPermisoAComponenteDto dto, 
        string usuarioAuditoria, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Desasigna un permiso de un componente UI
    /// </summary>
    Task DesasignarPermisoAsync(
        Guid idComponenteUI, 
        Guid idPermiso, 
        string usuarioAuditoria, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza el estado de permitido/denegado de un permiso en un componente
    /// </summary>
    Task<ComponenteUiPermisoDto> ActualizarPermisoAsync(
        Guid idComponenteUI, 
        Guid idPermiso, 
        bool permitido, 
        string usuarioAuditoria, 
        CancellationToken cancellationToken = default);
}

