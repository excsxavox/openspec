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

    /// <summary>
    /// Constructor del repositorio
    /// </summary>
    /// <param name="contexto">Contexto de base de datos</param>
    public PermisoRepositorio(MenuContextoDb contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Obtiene un permiso por su ID
    /// </summary>
    /// <param name="idPermiso">ID del permiso</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Permiso encontrado o null si no existe</returns>
    public async Task<Permiso?> ObtenerPorIdAsync(
        Guid idPermiso,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.Permisos
            .FirstOrDefaultAsync(p => p.IdPermiso == idPermiso, cancellationToken);
    }

    /// <summary>
    /// Obtiene permisos por sus IDs
    /// </summary>
    /// <param name="ids">Lista de IDs de permisos</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de permisos encontrados</returns>
    public async Task<IEnumerable<Permiso>> ObtenerPorIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.Permisos
            .Where(p => ids.Contains(p.IdPermiso))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene todos los permisos activos
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de permisos activos, ordenados por código de recurso y acción</returns>
    public async Task<IEnumerable<Permiso>> ObtenerTodosActivosAsync(
        CancellationToken cancellationToken = default)
    {
        return await _contexto.Permisos
            .Where(p => p.Activo)
            .OrderBy(p => p.CodigoRecurso)
            .ThenBy(p => p.CodigoAccion)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene permisos por código de recurso
    /// </summary>
    /// <param name="codigoRecurso">Código del recurso</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de permisos del recurso, ordenados por código de acción</returns>
    public async Task<IEnumerable<Permiso>> ObtenerPorCodigoRecursoAsync(
        string codigoRecurso,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.Permisos
            .Where(p => p.Activo && p.CodigoRecurso == codigoRecurso)
            .OrderBy(p => p.CodigoAccion)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Crea un nuevo permiso
    /// </summary>
    /// <param name="permiso">Permiso a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Permiso creado</returns>
    public async Task<Permiso> CrearAsync(
        Permiso permiso,
        CancellationToken cancellationToken = default)
    {
        await _contexto.Permisos.AddAsync(permiso, cancellationToken);
        await _contexto.SaveChangesAsync(cancellationToken);
        return permiso;
    }

    /// <summary>
    /// Actualiza un permiso existente
    /// </summary>
    /// <param name="permiso">Permiso a actualizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task ActualizarAsync(
        Permiso permiso,
        CancellationToken cancellationToken = default)
    {
        _contexto.Permisos.Update(permiso);
        await _contexto.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Verifica si existe un permiso con el código de recurso y acción especificados
    /// </summary>
    /// <param name="codigoRecurso">Código del recurso</param>
    /// <param name="codigoAccion">Código de la acción</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si existe, False en caso contrario</returns>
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

