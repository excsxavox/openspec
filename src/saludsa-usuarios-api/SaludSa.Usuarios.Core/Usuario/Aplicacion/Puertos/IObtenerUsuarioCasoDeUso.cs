using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de obtener un usuario por su ID
/// </summary>
public interface IObtenerUsuarioCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para obtener un usuario por su identificador
    /// </summary>
    /// <param name="idUsuario">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con los datos del usuario</returns>
    Task<UsuarioRespuesta> EjecutarAsync(Guid idUsuario, CancellationToken cancellationToken = default);
}
