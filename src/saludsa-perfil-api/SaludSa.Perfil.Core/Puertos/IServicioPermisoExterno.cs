namespace SaludSa.Perfil.Core.Puertos;

/// <summary>
/// Puerto para obtener permisos desde el microservicio de Menu
/// </summary>
public interface IServicioPermisoExterno
{
    /// <summary>
    /// Obtiene permisos por sus IDs
    /// </summary>
    Task<List<PermisoExternoVO>> ObtenerPermisosPorIdsAsync(
        List<Guid> idsPermisos,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los permisos de un componente UI
    /// </summary>
    Task<List<ComponenteUiPermisoExternoVO>> ObtenerPermisosPorComponenteAsync(
        Guid idComponenteUI,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Value Object para representar un permiso obtenido externamente
/// </summary>
public record PermisoExternoVO(
    Guid IdPermiso,
    string CodigoRecurso,
    string NombreRecurso,
    string CodigoAccion,
    string NombreAccion,
    string? API,
    string? DescripcionPermiso,
    bool Activo);

/// <summary>
/// Value Object para representar la relación ComponenteUI-Permiso obtenida externamente
/// </summary>
public record ComponenteUiPermisoExternoVO(
    Guid IdComponenteUiPermiso,
    Guid IdComponenteUI,
    Guid IdPermiso,
    bool Permitido,
    bool Activo,
    PermisoExternoVO Permiso);

