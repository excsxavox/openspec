using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para cambiar el estado de un usuario (activar/inactivar)
/// </summary>
public class CambiarEstadoUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ILogger<CambiarEstadoUsuarioCasoDeUso> _logger;

    public CambiarEstadoUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ILogger<CambiarEstadoUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _logger = logger;
    }

    public async Task EjecutarAsync(
        Guid idUsuario,
        bool activo,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Cambiando estado del usuario con ID: {IdUsuario} a {Estado}", idUsuario, activo ? "Activo" : "Inactivo");

        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuario, cancellationToken);
        if (usuario == null)
        {
            throw new UsuarioNoEncontradoExcepcion(idUsuario);
        }

        // Verificar si el estado ya es el deseado
        if (usuario.Activo == activo)
        {
            _logger.LogInformation("El usuario {IdUsuario} ya está {Estado}", idUsuario, activo ? "activo" : "inactivo");
            return; // No hacer nada si ya está en el estado deseado
        }

        // Cambiar el estado del usuario
        if (activo)
        {
            usuario.Activar("sistema");
            _logger.LogInformation("Usuario activado: {IdUsuario}", idUsuario);
        }
        else
        {
            usuario.Desactivar("sistema");
            _logger.LogInformation("Usuario inactivado: {IdUsuario}", idUsuario);
        }

        await _usuarioRepositorio.ActualizarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        _logger.LogInformation("Estado del usuario cambiado exitosamente: {IdUsuario}, Estado: {Estado}", idUsuario, activo ? "Activo" : "Inactivo");
    }
}

