using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Repositorio para la entidad Compania
/// </summary>
public interface ICompaniaRepositorio
{
    /// <summary>
    /// Obtiene una compañía por su ID
    /// </summary>
    Task<Compania?> ObtenerPorIdAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una compañía por su código
    /// </summary>
    Task<Compania?> ObtenerPorCodigoAsync(string? codigoCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las compañías activas
    /// </summary>
    Task<List<Compania>> ObtenerActivasAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene compañías con paginación
    /// </summary>
    Task<(List<Compania> Companias, int Total)> ObtenerConPaginacionAsync(
        int numeroPagina,
        int tamanoPagina,
        string? terminoBusqueda = null,
        bool? soloActivas = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega una nueva compañía
    /// </summary>
    Task AgregarAsync(Compania compania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una compañía existente
    /// </summary>
    Task ActualizarAsync(Compania compania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina una compañía
    /// </summary>
    Task EliminarAsync(Compania compania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe una compañía con el código especificado
    /// </summary>
    Task<bool> ExistePorCodigoAsync(string? codigoCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los cambios pendientes
    /// </summary>
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}

