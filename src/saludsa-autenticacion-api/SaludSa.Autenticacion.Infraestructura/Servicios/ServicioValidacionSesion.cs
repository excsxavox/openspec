using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio de validación de sesiones para el microservicio de autenticación.
/// Verifica en BD si el usuario tiene una sesión activa.
/// </summary>
public class ServicioValidacionSesion : IServicioValidacionSesion
{
    private readonly ISesionRepositorio _sesionRepositorio;

    /// <summary>
    /// Constructor del servicio de validación de sesiones
    /// </summary>
    /// <param name="sesionRepositorio">Repositorio para acceso a sesiones</param>
    public ServicioValidacionSesion(ISesionRepositorio sesionRepositorio)
    {
        _sesionRepositorio = sesionRepositorio;
    }

    /// <summary>
    /// Verifica si el usuario tiene una sesión activa en la base de datos.
    /// </summary>
    public async Task<bool> TieneSesionActivaAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        var sesionActiva = await _sesionRepositorio.ObtenerSesionActivaPorUsuarioAsync(idUsuario, cancellationToken);
        return sesionActiva != null;
    }

    /// <summary>
    /// Verifica si el usuario tiene una sesión específica activa en la base de datos.
    /// </summary>
    public async Task<bool> TieneSesionActivaAsync(Guid idUsuario, Guid? idSesion, CancellationToken cancellationToken = default)
    {
        // Si se especifica IdSesion, buscar ESA sesión específica
        if (idSesion.HasValue)
        {
            var sesion = await _sesionRepositorio.ObtenerSesionPorIdAsync(idSesion.Value, cancellationToken);
            return sesion != null && sesion.IdUsuario == idUsuario && sesion.EstaActiva;
        }

        // Si no, buscar cualquier sesión activa del usuario
        var sesionActiva = await _sesionRepositorio.ObtenerSesionActivaPorUsuarioAsync(idUsuario, cancellationToken);
        return sesionActiva != null && sesionActiva.EstaActiva;
    }
}

