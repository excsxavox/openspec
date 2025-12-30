using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Repositorio para la entidad UsuarioZona
/// </summary>
public interface IUsuarioZonaRepositorio
{
    /// <summary>
    /// Obtiene la relación usuario-zona por usuario
    /// </summary>
    Task<UsuarioZona?> ObtenerPorUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la relación usuario-zona por usuario y zona
    /// </summary>
    Task<UsuarioZona?> ObtenerPorUsuarioYZonaAsync(Guid idUsuario, Guid idZona, CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega una nueva relación usuario-zona
    /// </summary>
    Task AgregarAsync(UsuarioZona usuarioZona, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una relación usuario-zona existente
    /// </summary>
    Task ActualizarAsync(UsuarioZona usuarioZona, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los cambios pendientes
    /// </summary>
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}

