using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Opciones para consulta paginada de usuarios
/// </summary>
public record ObtenerUsuariosOpciones(
    int NumeroPagina,
    int TamanoPagina,
    Guid IdCompania,  // MANDATORY - filters Usuarios table
    List<Guid>? IdsUsuariosFiltrados = null,
    string? Estado = null,
    string? Identificacion = null,
    string? Correo = null,
    string? Busqueda = null  // Búsqueda general que filtra por nombres, apellidos, identificación y correo
);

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
    /// Obtiene un usuario por su IdAffinity (vendedor/asesor; para mostrar nombre en reportes).
    /// </summary>
    /// <param name="idAffinity">IdAffinity del usuario.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Usuario encontrado o null si no existe.</returns>
    Task<Entidades.Usuario?> ObtenerPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default);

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
    /// <param name="opciones">Opciones de consulta con paginación y filtros</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con lista de usuarios y total de registros</returns>
    Task<(List<Entidades.Usuario> Usuarios, int Total)> ObtenerConPaginacionAsync(
        ObtenerUsuariosOpciones opciones,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los usuarios con filtros (sin paginación, para exportación)
    /// </summary>
    /// <param name="idCompania">ID de la compañía (IdTenant) para filtrar usuarios (requerido). Solo se retornarán usuarios de esa compañía.</param>
    /// <param name="idsUsuariosFiltrados">Lista de IDs de usuarios pre-filtrados por perfiles (opcional). Si se proporciona, solo se retornarán estos usuarios.</param>
    /// <param name="estado">Filtro opcional por estado (ACTIVO/INACTIVO)</param>
    /// <param name="identificacion">Filtro opcional por identificación (búsqueda parcial)</param>
    /// <param name="correo">Filtro opcional por correo (búsqueda parcial)</param>
    /// <param name="busqueda">Búsqueda general que filtra por nombres, apellidos, identificación y correo (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task<List<Entidades.Usuario>> ObtenerTodosConFiltrosAsync(
        Guid idCompania,
        List<Guid>? idsUsuariosFiltrados = null,
        string? estado = null,
        string? identificacion = null,
        string? correo = null,
        string? busqueda = null,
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

    /// <summary>
    /// Obtiene usuarios de una compañía que están asignados a los lugares especificados
    /// </summary>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="idsLugares">Lista de IDs de lugares para filtrar usuarios</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de usuarios asignados a los lugares especificados</returns>
    Task<List<Entidades.Usuario>> ObtenerPorLugaresAsync(
        Guid idCompania,
        List<Guid> idsLugares,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene usuarios de una compañía que están asignados a los lugares especificados y tienen alguno de los IDs de usuarios especificados
    /// </summary>
    /// <param name="idCompania">ID de la compañía</param>
    /// <param name="idsUsuarios">Lista de IDs de usuarios para filtrar (típicamente obtenidos por perfil)</param>
    /// <param name="idsLugares">Lista de IDs de lugares para filtrar usuarios</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de usuarios que tienen alguno de los IDs especificados Y están asignados a alguno de los lugares especificados</returns>
    Task<List<Entidades.Usuario>> ObtenerPorUsuariosYLugaresAsync(
        Guid idCompania,
        List<Guid> idsUsuarios,
        List<Guid> idsLugares,
        CancellationToken cancellationToken = default);
}
