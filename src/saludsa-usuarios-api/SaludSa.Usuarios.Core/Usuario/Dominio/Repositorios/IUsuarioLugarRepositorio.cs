using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Repositorio para la entidad UsuarioLugar
/// </summary>
public interface IUsuarioLugarRepositorio
{
    /// <summary>
    /// Obtiene todas las relaciones usuario-lugar por usuario
    /// </summary>
    Task<List<UsuarioLugar>> ObtenerPorUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene solo las relaciones usuario-lugar activas (Activo = 1) por usuario.
    /// Usar para contexto de zona y filtros que deben considerar únicamente el lugar activo del usuario.
    /// </summary>
    Task<List<UsuarioLugar>> ObtenerPorUsuarioSoloActivosAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la relación usuario-lugar por usuario y lugar
    /// </summary>
    Task<UsuarioLugar?> ObtenerPorUsuarioYLugarAsync(Guid idUsuario, Guid idLugar, CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega una nueva relación usuario-lugar
    /// </summary>
    Task AgregarAsync(UsuarioLugar usuarioLugar, CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega múltiples relaciones usuario-lugar
    /// </summary>
    Task AgregarRangoAsync(IEnumerable<UsuarioLugar> usuarioLugares, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una relación usuario-lugar existente
    /// </summary>
    Task ActualizarAsync(UsuarioLugar usuarioLugar, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los cambios pendientes
    /// </summary>
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}

