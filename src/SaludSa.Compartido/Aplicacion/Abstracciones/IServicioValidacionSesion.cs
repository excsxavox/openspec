namespace SaludSa.Compartido.Aplicacion.Abstracciones;

/// <summary>
/// Puerto para validar si un usuario tiene una sesión activa.
/// Debe ser implementado por cada microservicio que maneje sesiones.
/// </summary>
public interface IServicioValidacionSesion
{
    /// <summary>
    /// Verifica si el usuario tiene una sesión activa.
    /// </summary>
    /// <param name="idUsuario">ID del usuario a validar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si tiene sesión activa, False en caso contrario</returns>
    Task<bool> TieneSesionActivaAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si el usuario tiene una sesión específica activa.
    /// </summary>
    /// <param name="idUsuario">ID del usuario a validar</param>
    /// <param name="idSesion">ID de la sesión específica a validar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si tiene sesión activa, False en caso contrario</returns>
    Task<bool> TieneSesionActivaAsync(Guid idUsuario, Guid? idSesion, CancellationToken cancellationToken = default);
}

