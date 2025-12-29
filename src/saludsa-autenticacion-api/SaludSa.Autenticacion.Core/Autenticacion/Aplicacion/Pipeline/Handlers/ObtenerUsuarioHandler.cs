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

    public ObtenerUsuarioHandler(
        IServicioClienteUsuarios servicioClienteUsuarios,
        ILogger<ObtenerUsuarioHandler> logger)
    {
        _servicioClienteUsuarios = servicioClienteUsuarios;
        _logger = logger;
    }

    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos clave, saltar este handler
        if (contexto.TieneErrores || contexto.SesionOAuth == null || contexto.InfoUsuarioMicrosoft == null)
        {
            return;
        }

        var correo = contexto.InfoUsuarioMicrosoft.Correo.Trim();

        _logger.LogInformation("Obteniendo usuario de la base de datos vía gRPC por correo");

        try
        {
            // Obtener usuario por correo electrónico
            var usuario = await _servicioClienteUsuarios.ObtenerPorCorreoAsync(
                correo,
                cancellationToken);

            if (usuario == null)
            {
                _logger.LogError("Usuario no encontrado para correo: {Correo}", correo);
                contexto.AgregarError("Usuario no encontrado.");
                return;
            }

            // Validar que el usuario esté activo
            if (!usuario.Activo)
            {
                _logger.LogWarning("Usuario inactivo intentó autenticarse: {IdUsuario}", usuario.IdUsuario);
                contexto.AgregarError("Usuario inactivo.");
                return;
            }

            contexto.Usuario = usuario;
            _logger.LogInformation("Usuario encontrado y validado: {IdUsuario} - {TipoUsuario}", 
                usuario.IdUsuario, usuario.TipoUsuario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener usuario de la base de datos");
            contexto.AgregarError("Error al obtener información del usuario. Intente nuevamente.");
        }
    }
}
