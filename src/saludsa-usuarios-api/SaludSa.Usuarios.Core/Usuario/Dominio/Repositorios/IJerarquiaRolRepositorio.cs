using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Repositorio para la entidad JerarquiaRol
/// </summary>
public interface IJerarquiaRolRepositorio
{
    /// <summary>
    /// Obtiene un rol por su ID
    /// </summary>
    Task<JerarquiaRol?> ObtenerPorIdAsync(Guid idRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un rol por su código
    /// </summary>
    Task<JerarquiaRol?> ObtenerPorCodigoAsync(string codigoRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los roles de una compañía
    /// </summary>
    Task<List<JerarquiaRol>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los roles hijos de un rol padre
    /// </summary>
    Task<List<JerarquiaRol>> ObtenerHijosAsync(Guid idRolPadre, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los roles raíz de una compañía (sin padre)
    /// </summary>
    Task<List<JerarquiaRol>> ObtenerRaicesPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega un nuevo rol
    /// </summary>
    Task AgregarAsync(JerarquiaRol rol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un rol existente
    /// </summary>
    Task ActualizarAsync(JerarquiaRol rol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina un rol
    /// </summary>
    Task EliminarAsync(JerarquiaRol rol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe un rol con el código especificado
    /// </summary>
    Task<bool> ExistePorCodigoAsync(string codigoRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los cambios pendientes
    /// </summary>
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}

