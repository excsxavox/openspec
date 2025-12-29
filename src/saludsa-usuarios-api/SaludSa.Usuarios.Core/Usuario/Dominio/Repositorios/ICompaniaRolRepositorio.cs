using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Repositorio para la entidad CompaniaRol
/// </summary>
public interface ICompaniaRolRepositorio
{
    /// <summary>
    /// Obtiene una relación compañía-rol por su ID
    /// </summary>
    Task<CompaniaRol?> ObtenerPorIdAsync(int idCompaniaRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las relaciones compañía-rol de una compañía
    /// </summary>
    Task<List<CompaniaRol>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las relaciones compañía-rol de un rol
    /// </summary>
    Task<List<CompaniaRol>> ObtenerPorRolAsync(Guid idRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una relación específica compañía-rol
    /// </summary>
    Task<CompaniaRol?> ObtenerPorCompaniaYRolAsync(Guid idCompania, Guid idRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega una nueva relación compañía-rol
    /// </summary>
    Task AgregarAsync(CompaniaRol companiaRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una relación compañía-rol existente
    /// </summary>
    Task ActualizarAsync(CompaniaRol companiaRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina una relación compañía-rol
    /// </summary>
    Task EliminarAsync(CompaniaRol companiaRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe una relación compañía-rol
    /// </summary>
    Task<bool> ExisteAsync(Guid idCompania, Guid idRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los cambios pendientes
    /// </summary>
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}

