using Microsoft.EntityFrameworkCore;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Salida;
using SaludSa.Menu.Infraestructura.Persistencia;

namespace SaludSa.Menu.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de relaciones ComponenteUI-Permiso
/// </summary>
public class ComponenteUiPermisoRepositorio : IComponenteUiPermisoRepositorio
{
    private readonly MenuContextoDb _contexto;

    /// <summary>
    /// Constructor del repositorio
    /// </summary>
    /// <param name="contexto">Contexto de base de datos</param>
    public ComponenteUiPermisoRepositorio(MenuContextoDb contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Obtiene todas las relaciones ComponenteUI-Permiso para un componente UI
    /// </summary>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de relaciones activas con sus permisos incluidos</returns>
    public async Task<IEnumerable<ComponenteUiPermiso>> ObtenerPorComponenteUIAsync(
        Guid idComponenteUI,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.ComponenteUiPermisos
            .Include(cup => cup.Permiso)
            .Where(cup => cup.IdComponenteUI == idComponenteUI && cup.Activo)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene todas las relaciones ComponenteUI-Permiso para un permiso
    /// </summary>
    /// <param name="idPermiso">ID del permiso</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de relaciones activas con sus componentes UI incluidos</returns>
    public async Task<IEnumerable<ComponenteUiPermiso>> ObtenerPorPermisoAsync(
        Guid idPermiso,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.ComponenteUiPermisos
            .Include(cup => cup.ComponenteUI)
            .Where(cup => cup.IdPermiso == idPermiso && cup.Activo)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene una relación específica ComponenteUI-Permiso
    /// </summary>
    /// <param name="idComponenteUI">ID del componente UI</param>
    /// <param name="idPermiso">ID del permiso</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Relación encontrada o null si no existe</returns>
    public async Task<ComponenteUiPermiso?> ObtenerPorComponenteYPermisoAsync(
        Guid idComponenteUI,
        Guid idPermiso,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.ComponenteUiPermisos
            .FirstOrDefaultAsync(
                cup => cup.IdComponenteUI == idComponenteUI && 
                      cup.IdPermiso == idPermiso, 
                cancellationToken);
    }

    /// <summary>
    /// Crea una nueva relación ComponenteUI-Permiso
    /// </summary>
    /// <param name="componenteUiPermiso">Relación a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Relación creada</returns>
    public async Task<ComponenteUiPermiso> CrearAsync(
        ComponenteUiPermiso componenteUiPermiso,
        CancellationToken cancellationToken = default)
    {
        await _contexto.ComponenteUiPermisos.AddAsync(componenteUiPermiso, cancellationToken);
        await _contexto.SaveChangesAsync(cancellationToken);
        return componenteUiPermiso;
    }

    /// <summary>
    /// Actualiza una relación ComponenteUI-Permiso existente
    /// </summary>
    /// <param name="componenteUiPermiso">Relación a actualizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task ActualizarAsync(
        ComponenteUiPermiso componenteUiPermiso,
        CancellationToken cancellationToken = default)
    {
        _contexto.ComponenteUiPermisos.Update(componenteUiPermiso);
        await _contexto.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Elimina físicamente una relación ComponenteUI-Permiso
    /// </summary>
    /// <param name="componenteUiPermiso">Relación a eliminar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task EliminarAsync(
        ComponenteUiPermiso componenteUiPermiso,
        CancellationToken cancellationToken = default)
    {
        _contexto.ComponenteUiPermisos.Remove(componenteUiPermiso);
        await _contexto.SaveChangesAsync(cancellationToken);
    }
}

