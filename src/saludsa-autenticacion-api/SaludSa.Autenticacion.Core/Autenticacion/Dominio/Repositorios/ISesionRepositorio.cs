using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestión de sesiones de usuario
/// </summary>
public interface ISesionRepositorio
{
    /// <summary>
    /// Crea una nueva sesión en la base de datos
    /// </summary>
    Task<Sesion> CrearSesionAsync(Sesion sesion, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene la sesión activa de un usuario
    /// </summary>
    Task<Sesion?> ObtenerSesionActivaPorUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene una sesión por su ID
    /// </summary>
    Task<Sesion?> ObtenerSesionPorIdAsync(Guid idSesion, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Actualiza la fecha de última actividad de una sesión
    /// </summary>
    Task ActualizarUltimaActividadAsync(Guid idSesion, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Finaliza una sesión (marca como inactiva)
    /// </summary>
    Task FinalizarSesionAsync(Guid idSesion, string motivo, CancellationToken cancellationToken = default);
}

