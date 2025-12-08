using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para eliminar (desactivar) un usuario
/// </summary>
public class EliminarUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ILogger<EliminarUsuarioCasoDeUso> _logger;

    public EliminarUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ILogger<EliminarUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _logger = logger;
    }

    public async Task EjecutarAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Eliminando usuario con ID: {IdUsuario}", idUsuario);

        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuario, cancellationToken);
        if (usuario == null)
        {
            throw new UsuarioNoEncontradoExcepcion(idUsuario);
        }

        // Desactivar usuario (soft delete)
        usuario.Desactivar();

        await _usuarioRepositorio.ActualizarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        _logger.LogInformation("Usuario desactivado exitosamente: {IdUsuario}", idUsuario);
    }
}
