using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que obtiene el usuario de la base de datos vía gRPC
/// y valida que esté activo
/// </summary>
public class ObtenerUsuarioHandler : CallbackHandler
{
    private readonly IServicioClienteUsuarios _servicioClienteUsuarios;
    private readonly ILogger<ObtenerUsuarioHandler> _logger;

    /// <summary>
    /// Constructor del handler
    /// </summary>
    /// <param name="servicioClienteUsuarios">Servicio cliente gRPC para obtener usuarios</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ObtenerUsuarioHandler(
        IServicioClienteUsuarios servicioClienteUsuarios,
        ILogger<ObtenerUsuarioHandler> logger)
    {
        _servicioClienteUsuarios = servicioClienteUsuarios;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene el usuario de la base de datos vía gRPC y valida que esté activo
    /// </summary>
    /// <param name="contexto">Contexto compartido del callback OAuth</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos clave, saltar este handler
        if (contexto.TieneErrores || contexto.SesionOAuth == null || contexto.InfoUsuarioMicrosoft == null)
        {
            return;
        }

        var correo = contexto.InfoUsuarioMicrosoft.Correo.Trim();

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo usuario de la base de datos vía gRPC por correo");
        }

        try
        {
            // Obtener usuario por correo electrónico
            var usuario = await _servicioClienteUsuarios.ObtenerPorCorreoAsync(
                correo,
                cancellationToken);

            if (usuario == null)
            {
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError("Usuario no encontrado para correo: {Correo}", correo);
                }
                contexto.AgregarError("Usuario no encontrado.");
                return;
            }

            // Validar que el usuario esté activo
            if (!usuario.Activo)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    var idUsuario = usuario.IdUsuario;
                    _logger.LogWarning("Usuario inactivo intentó autenticarse: {IdUsuario}", idUsuario);
                }
                contexto.AgregarError("Usuario inactivo.");
                return;
            }

            contexto.Usuario = usuario;
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idUsuario = usuario.IdUsuario;
                var tipoUsuario = usuario.TipoUsuario;
                _logger.LogInformation("Usuario encontrado y validado: {IdUsuario} - {TipoUsuario}", 
                    idUsuario, tipoUsuario);
            }
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener usuario de la base de datos");
            }
            contexto.AgregarError("Error al obtener información del usuario. Intente nuevamente.");
        }
    }
}
