using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Repositorio para la entidad Usuario
/// </summary>
public interface IUsuarioRepositorio
{
    /// <summary>
    /// Obtiene un usuario por su ID
    /// </summary>
    Task<Entidades.Usuario?> ObtenerPorIdAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un usuario por su correo (encriptado)
    /// </summary>
    Task<Entidades.Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los usuarios activos de un tenant (relación de negocio)
    /// NOTA: idCompania ahora representa IdTenant de CompaniaNegocio
    /// </summary>
    Task<List<Entidades.Usuario>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene usuarios con paginación y filtros
    /// </summary>
    /// <param name="numeroPagina">Número de página</param>
    /// <param name="tamanoPagina">Tamaño de página</param>
    /// <param name="idCompania">ID de compañía (obligatorio) - filtra tabla Usuarios por IdCompania</param>
    /// <param name="idsUsuariosFiltrados">IDs de usuarios pre-filtrados por Perfil API. Si es null, no filtra.</param>
    /// <param name="estado">Filtro por estado</param>
    /// <param name="identificacion">Filtro por identificación</param>
    /// <param name="correo">Filtro por correo</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con lista de usuarios y total de registros</returns>
    Task<(List<Entidades.Usuario> Usuarios, int Total)> ObtenerConPaginacionAsync(
        int numeroPagina,
        int tamanoPagina,
        Guid idCompania,  // MANDATORY - filters Usuarios table
        List<Guid>? idsUsuariosFiltrados = null,
        string? estado = null,
        string? identificacion = null,
        string? correo = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los usuarios con filtros (sin paginación, para exportación)
    /// </summary>
    Task<List<Entidades.Usuario>> ObtenerTodosConFiltrosAsync(
        string? estado = null,
        string? identificacion = null,
        string? correo = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega un nuevo usuario
    /// </summary>
    Task AgregarAsync(Entidades.Usuario usuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un usuario existente
    /// </summary>
    Task ActualizarAsync(Entidades.Usuario usuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina un usuario
    /// </summary>
    Task EliminarAsync(Entidades.Usuario usuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe un usuario con el correo especificado
    /// </summary>
    Task<bool> ExistePorCorreoAsync(string correo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe un usuario con la identificación especificada
    /// </summary>
    Task<bool> ExistePorIdentificacionAsync(string identificacion, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los cambios pendientes
    /// </summary>
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene usuarios por compañía y nivel jerárquico específico
    /// </summary>
    Task<List<Entidades.Usuario>> ObtenerPorCompaniaYNivelJerarquiaAsync(
        Guid idCompania,
        int nivelJerarquia,
        CancellationToken cancellationToken = default);
}
