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
    
    /// <summary>
    /// Obtiene los IDs de usuarios que tienen ALGUNO de los perfiles especificados
    /// IMPORTANTE: idCompania es OBLIGATORIO para filtrar tabla Perfil y tabla PerfilUsuario
    /// </summary>
    /// <param name="idPerfiles">Lista de IDs de perfiles a buscar</param>
    /// <param name="idCompania">ID de compañía (OBLIGATORIO) - filtra Perfil y PerfilUsuario por compañía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de IDs de usuarios que tienen al menos uno de los perfiles en esta compañía</returns>
    Task<List<Guid>> ObtenerUsuariosPorPerfilesAsync(
        List<Guid> idPerfiles, 
        Guid idCompania,  // CHANGED: Now MANDATORY (no default value, no nullable)
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los IDs de usuarios que tienen un perfil con un ComponenteUI cuyo CodigoComponente coincide.
    /// </summary>
    /// <param name="idCompania">ID de compañía (obligatorio)</param>
    /// <param name="codigoComponenteUI">Código del componente UI (ej: USUARIOS, VENTAS)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de IDs de usuarios</returns>
    Task<List<Guid>> ObtenerUsuariosPorCodigoComponenteUIAsync(
        Guid idCompania,
        string codigoComponenteUI,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene perfiles activos para múltiples usuarios en una sola llamada (batch)
    /// IMPORTANTE: idCompania es OBLIGATORIO para filtrar tabla PerfilUsuario por compañía
    /// </summary>
    /// <param name="idsUsuarios">Lista de IDs de usuarios</param>
    /// <param name="idCompania">ID de compañía (OBLIGATORIO) - filtra tabla PerfilUsuario por IdCompania</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Diccionario de IdUsuario → PerfilDto con perfiles activos de la compañía</returns>
    Task<Dictionary<Guid, PerfilDto?>> ObtenerPerfilesActivosPorUsuariosAsync(
        List<Guid> idsUsuarios,
        Guid idCompania,  // CHANGED: Now MANDATORY (no default value, no nullable)
        CancellationToken cancellationToken = default);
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

