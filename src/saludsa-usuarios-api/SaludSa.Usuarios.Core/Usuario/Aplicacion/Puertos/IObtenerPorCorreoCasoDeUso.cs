using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener un usuario por correo
/// </summary>
public interface IObtenerPorCorreoCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para obtener un usuario por su correo electrónico
    /// </summary>
    /// <param name="solicitud">Solicitud con el correo del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con la información del usuario</returns>
    Task<UsuarioRespuesta> EjecutarAsync(ObtenerPorCorreoSolicitud solicitud, CancellationToken cancellationToken = default);
}
