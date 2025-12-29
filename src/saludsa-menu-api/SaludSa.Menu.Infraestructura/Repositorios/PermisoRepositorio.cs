using Microsoft.EntityFrameworkCore;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Salida;
using SaludSa.Menu.Infraestructura.Persistencia;

namespace SaludSa.Menu.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de permisos
/// </summary>
public class PermisoRepositorio : IPermisoRepositorio
{
    private readonly MenuContextoDb _contexto;

    public PermisoRepositorio(MenuContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<Permiso?> ObtenerPorIdAsync(
        Guid idPermiso,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.Permisos
            .FirstOrDefaultAsync(p => p.IdPermiso == idPermiso, cancellationToken);
    }

    public async Task<IEnumerable<Permiso>> ObtenerPorIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.Permisos
            .Where(p => ids.Contains(p.IdPermiso))
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Permiso>> ObtenerTodosActivosAsync(
        CancellationToken cancellationToken = default)
    {
        return await _contexto.Permisos
            .Where(p => p.Activo)
            .OrderBy(p => p.CodigoRecurso)
            .ThenBy(p => p.CodigoAccion)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Permiso>> ObtenerPorCodigoRecursoAsync(
        string codigoRecurso,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.Permisos
            .Where(p => p.Activo && p.CodigoRecurso == codigoRecurso)
            .OrderBy(p => p.CodigoAccion)
            .ToListAsync(cancellationToken);
    }

    public async Task<Permiso> CrearAsync(
        Permiso permiso,
        CancellationToken cancellationToken = default)
    {
        await _contexto.Permisos.AddAsync(permiso, cancellationToken);
        await _contexto.SaveChangesAsync(cancellationToken);
        return permiso;
    }

    public async Task ActualizarAsync(
        Permiso permiso,
        CancellationToken cancellationToken = default)
    {
        _contexto.Permisos.Update(permiso);
        await _contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ExistePorCodigoRecursoYAccionAsync(
        string codigoRecurso,
        string codigoAccion,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.Permisos
            .AnyAsync(p => p.CodigoRecurso == codigoRecurso && 
                          p.CodigoAccion == codigoAccion, 
                      cancellationToken);
    }
}

