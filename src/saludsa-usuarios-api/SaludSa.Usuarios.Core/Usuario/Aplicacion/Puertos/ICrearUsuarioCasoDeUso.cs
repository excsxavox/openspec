using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de crear un usuario.
/// </summary>
public interface ICrearUsuarioCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para crear un usuario desde una solicitud.
    /// </summary>
    /// <param name="solicitud">Solicitud con los datos del usuario a crear.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con el usuario creado.</returns>
    Task<UsuarioRespuesta> EjecutarAsync(
        CrearUsuarioSolicitud solicitud,
        CancellationToken cancellationToken = default);
}
