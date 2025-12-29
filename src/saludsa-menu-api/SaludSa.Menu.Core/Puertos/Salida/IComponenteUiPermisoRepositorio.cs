using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Core.Puertos.Salida;

/// <summary>
/// Puerto de salida para acceso a datos de relaciones ComponenteUI-Permiso
/// </summary>
public interface IComponenteUiPermisoRepositorio
{
    /// <summary>
    /// Obtiene los permisos de un componente UI
    /// </summary>
    Task<IEnumerable<ComponenteUiPermiso>> ObtenerPorComponenteUIAsync(
        Guid idComponenteUI,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los componentes UI que tienen un permiso específico
    /// </summary>
    Task<IEnumerable<ComponenteUiPermiso>> ObtenerPorPermisoAsync(
        Guid idPermiso,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una relación específica por componente y permiso
    /// </summary>
    Task<ComponenteUiPermiso?> ObtenerPorComponenteYPermisoAsync(
        Guid idComponenteUI,
        Guid idPermiso,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una nueva relación ComponenteUI-Permiso
    /// </summary>
    Task<ComponenteUiPermiso> CrearAsync(
        ComponenteUiPermiso componenteUiPermiso,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una relación existente
    /// </summary>
    Task ActualizarAsync(
        ComponenteUiPermiso componenteUiPermiso,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina una relación
    /// </summary>
    Task EliminarAsync(
        ComponenteUiPermiso componenteUiPermiso,
        CancellationToken cancellationToken = default);
}

