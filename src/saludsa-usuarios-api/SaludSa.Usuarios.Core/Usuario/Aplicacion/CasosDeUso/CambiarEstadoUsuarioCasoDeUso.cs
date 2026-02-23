using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para cambiar el estado de un usuario (activar/inactivar)
/// </summary>
public class CambiarEstadoUsuarioCasoDeUso : ICambiarEstadoUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;

    /// <summary>
    /// Constructor del caso de uso para cambiar estado de usuarios
    /// </summary>
    /// <param name="usuarioRepositorio">Repositorio para acceso a usuarios</param>
    public CambiarEstadoUsuarioCasoDeUso(IUsuarioRepositorio usuarioRepositorio)
    {
        _usuarioRepositorio = usuarioRepositorio ?? throw new ArgumentNullException(nameof(usuarioRepositorio));
    }

    /// <summary>
    /// Ejecuta el caso de uso para cambiar el estado de un usuario (activar/inactivar)
    /// </summary>
    /// <param name="idUsuario">ID del usuario a modificar</param>
    /// <param name="activo">Nuevo estado del usuario (true para activar, false para inactivar)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <exception cref="UsuarioNoEncontradoException">Si el usuario no existe</exception>
    public async Task EjecutarAsync(
        Guid idUsuario,
        bool activo,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuario, cancellationToken);
        if (usuario == null)
        {
            throw new UsuarioNoEncontradoException(idUsuario);
        }

        if (usuario.Activo == activo)
        {
            return;
        }

        if (activo)
        {
            usuario.Activar("sistema");
        }
        else
        {
            usuario.Desactivar("sistema");
        }

        await _usuarioRepositorio.ActualizarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);
    }
}

