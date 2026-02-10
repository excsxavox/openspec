using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Infraestructura.Autorizacion;

/// <summary>
/// Implementación básica del servicio de invalidación de permisos
/// Usa el servicio de cache directamente para invalidar permisos
/// </summary>
public class ServicioInvalidacionPermisos : IServicioInvalidacionPermisos
{
    private readonly IServicioCachePermisos _cachePermisos;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    public ServicioInvalidacionPermisos(
        IServicioCachePermisos cachePermisos,
        ILoggerPort logger)
    {
        _cachePermisos = cachePermisos ?? throw new ArgumentNullException(nameof(cachePermisos));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Invalida todos los permisos de un usuario específico
    /// </summary>
    public async Task InvalidarPermisosUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _cachePermisos.InvalidarPermisosUsuarioAsync(idUsuario, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al invalidar permisos del usuario {idUsuario}",
                ex);
            // No lanzar excepción: la invalidación es opcional
        }
    }

    /// <summary>
    /// Invalida los permisos de todos los usuarios que tienen un perfil específico
    /// NOTA: Esta implementación requiere que se proporcione la lista de usuarios afectados
    /// desde el caso de uso que llama este método
    /// </summary>
    public async Task InvalidarPermisosPerfilAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        // Esta implementación básica no puede obtener los usuarios automáticamente
        // porque requiere acceso a la base de datos de Perfil API
        // Los casos de uso deben proporcionar la lista de usuarios afectados
        // y llamar a InvalidarPermisosUsuarioAsync para cada uno
        
        await Task.CompletedTask;
    }

    /// <summary>
    /// Invalida los permisos relacionados con un ComponenteUI específico
    /// NOTA: Esta implementación requiere que se proporcione la lista de usuarios afectados
    /// </summary>
    public async Task InvalidarPermisosComponenteUIAsync(
        Guid idComponenteUI,
        CancellationToken cancellationToken = default)
    {
        // Similar a InvalidarPermisosPerfilAsync, requiere lista de usuarios afectados
        await Task.CompletedTask;
    }

    /// <summary>
    /// Invalida los permisos relacionados con un Permiso específico
    /// Si se proporciona rutaApi, invalida solo ese permiso específico para todos los usuarios afectados
    /// </summary>
    public async Task InvalidarPermisosPermisoAsync(
        Guid idPermiso,
        string? rutaApi = null,
        CancellationToken cancellationToken = default)
    {
        // Similar a los anteriores, requiere lista de usuarios afectados
        await Task.CompletedTask;
    }
}
