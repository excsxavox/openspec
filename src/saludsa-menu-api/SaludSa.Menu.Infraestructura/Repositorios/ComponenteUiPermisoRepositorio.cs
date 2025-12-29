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

    public ComponenteUiPermisoRepositorio(MenuContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<IEnumerable<ComponenteUiPermiso>> ObtenerPorComponenteUIAsync(
        Guid idComponenteUI,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.ComponenteUiPermisos
            .Include(cup => cup.Permiso)
            .Where(cup => cup.IdComponenteUI == idComponenteUI && cup.Activo)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ComponenteUiPermiso>> ObtenerPorPermisoAsync(
        Guid idPermiso,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.ComponenteUiPermisos
            .Include(cup => cup.ComponenteUI)
            .Where(cup => cup.IdPermiso == idPermiso && cup.Activo)
            .ToListAsync(cancellationToken);
    }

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

    public async Task<ComponenteUiPermiso> CrearAsync(
        ComponenteUiPermiso componenteUiPermiso,
        CancellationToken cancellationToken = default)
    {
        await _contexto.ComponenteUiPermisos.AddAsync(componenteUiPermiso, cancellationToken);
        await _contexto.SaveChangesAsync(cancellationToken);
        return componenteUiPermiso;
    }

    public async Task ActualizarAsync(
        ComponenteUiPermiso componenteUiPermiso,
        CancellationToken cancellationToken = default)
    {
        _contexto.ComponenteUiPermisos.Update(componenteUiPermiso);
        await _contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task EliminarAsync(
        ComponenteUiPermiso componenteUiPermiso,
        CancellationToken cancellationToken = default)
    {
        _contexto.ComponenteUiPermisos.Remove(componenteUiPermiso);
        await _contexto.SaveChangesAsync(cancellationToken);
    }
}

