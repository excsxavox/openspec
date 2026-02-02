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

    /// <summary>
    /// Constructor del caso de uso para cambiar estado de usuarios
    /// </summary>
    /// <param name="usuarioRepositorio">Repositorio para acceso a usuarios</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public CambiarEstadoUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ILogger<CambiarEstadoUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _logger = logger;
    }

    /// <summary>
    /// Ejecuta el caso de uso para cambiar el estado de un usuario (activar/inactivar)
    /// </summary>
    /// <param name="idUsuario">ID del usuario a modificar</param>
    /// <param name="activo">Nuevo estado del usuario (true para activar, false para inactivar)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <exception cref="UsuarioNoEncontradoExcepcion">Si el usuario no existe</exception>
    public async Task EjecutarAsync(
        Guid idUsuario,
        bool activo,
        CancellationToken cancellationToken = default)
    {
        var estadoTexto = activo ? "Activo" : "Inactivo";
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Cambiando estado del usuario con ID: {IdUsuario} a {Estado}", idUsuario, estadoTexto);
        }

        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuario, cancellationToken);
        if (usuario == null)
        {
            throw new UsuarioNoEncontradoExcepcion(idUsuario);
        }

        // Verificar si el estado ya es el deseado
        if (usuario.Activo == activo)
        {
            var estadoActual = activo ? "activo" : "inactivo";
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("El usuario {IdUsuario} ya está {Estado}", idUsuario, estadoActual);
            }
            return; // No hacer nada si ya está en el estado deseado
        }

        // Cambiar el estado del usuario
        if (activo)
        {
            usuario.Activar("sistema");
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Usuario activado: {IdUsuario}", idUsuario);
            }
        }
        else
        {
            usuario.Desactivar("sistema");
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Usuario inactivado: {IdUsuario}", idUsuario);
            }
        }

        await _usuarioRepositorio.ActualizarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Estado del usuario cambiado exitosamente: {IdUsuario}, Estado: {Estado}", idUsuario, estadoTexto);
        }
    }
}

