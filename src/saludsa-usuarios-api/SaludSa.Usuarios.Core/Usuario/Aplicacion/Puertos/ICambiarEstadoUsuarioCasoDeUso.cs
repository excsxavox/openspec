namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de cambiar el estado de un usuario (activar/inactivar)
/// </summary>
public interface ICambiarEstadoUsuarioCasoDeUso
{
    /// <summary>
    /// Ejecuta el caso de uso para cambiar el estado de un usuario
    /// </summary>
    /// <param name="idUsuario">ID del usuario a modificar</param>
    /// <param name="activo">Nuevo estado (true para activar, false para inactivar)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task EjecutarAsync(Guid idUsuario, bool activo, CancellationToken cancellationToken = default);
}
