using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para inactivar un usuario (DELETE lógico) según el prompt
/// </summary>
public class InactivarUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ILogger<InactivarUsuarioCasoDeUso> _logger;

    public InactivarUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ILogger<InactivarUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _logger = logger;
    }

    public async Task EjecutarAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Inactivando usuario con ID: {IdUsuario}", idUsuario);

        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuario, cancellationToken);
        if (usuario == null)
        {
            throw new UsuarioNoEncontradoExcepcion(idUsuario);
        }

        // Evitar doble inactivación
        if (!usuario.Activo)
        {
            _logger.LogWarning("El usuario {IdUsuario} ya está inactivo", idUsuario);
            throw new ValidacionDominioExcepcion("El usuario ya está inactivo");
        }

        // Desactivar usuario (soft delete)
        usuario.Desactivar("sistema");

        await _usuarioRepositorio.ActualizarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        _logger.LogInformation("Usuario inactivado exitosamente: {IdUsuario}", idUsuario);
    }
}

