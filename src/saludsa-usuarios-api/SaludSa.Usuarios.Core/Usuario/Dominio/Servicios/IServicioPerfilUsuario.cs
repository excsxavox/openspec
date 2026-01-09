namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para obtener información de perfiles de usuarios
/// </summary>
public interface IServicioPerfilUsuario
{
    /// <summary>
    /// Obtiene el nombre del perfil activo de un usuario
    /// </summary>
    Task<string?> ObtenerNombrePerfilAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si un perfil existe y está activo
    /// </summary>
    Task<bool> VerificarPerfilActivoAsync(Guid idPerfil, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un perfil por su ID vía gRPC
    /// </summary>
    Task<PerfilDto?> ObtenerPerfilPorIdAsync(Guid idPerfil, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el ID del perfil activo de un usuario
    /// </summary>
    Task<Guid?> ObtenerIdPerfilAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asigna un perfil a un usuario
    /// </summary>
    Task AsignarPerfilAUsuarioAsync(Guid idUsuario, Guid idPerfil, Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza el perfil asignado a un usuario
    /// </summary>
    Task ActualizarPerfilUsuarioAsync(Guid idUsuario, Guid idPerfil, Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los perfiles activos por compañía
    /// </summary>
    Task<List<PerfilDto>> ObtenerPerfilesPorCompaniaAsync(Guid? idCompania, CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO para transferencia de datos de perfil desde gRPC
/// </summary>
public record PerfilDto(
    Guid IdPerfil,
    string CodigoPerfil,
    string NombrePerfil,
    string DescripcionPerfil,
    Guid IdCompania,
    bool Activo
);

