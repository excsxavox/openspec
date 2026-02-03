using Microsoft.Extensions.Logging;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que valida que el correo de Microsoft coincida con el correo original
/// </summary>
public class ValidarCorreoHashHandler : CallbackHandler
{
    private readonly ILogger<ValidarCorreoHashHandler> _logger;

    /// <summary>
    /// Constructor del handler
    /// </summary>
    /// <param name="logger">Logger para registro de eventos</param>
    public ValidarCorreoHashHandler(
        ILogger<ValidarCorreoHashHandler> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Valida que el correo de Microsoft coincida con el correo del usuario en la base de datos
    /// </summary>
    /// <param name="contexto">Contexto compartido del callback OAuth</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    protected override Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos, saltar este handler
        if (contexto.TieneErrores || 
            contexto.SesionOAuth == null || 
            contexto.InfoUsuarioMicrosoft == null ||
            contexto.Usuario == null)
        {
            return Task.CompletedTask;
        }

        _logger.LogInformation("Validando que el correo de Microsoft coincida con el correo del usuario");

        try
        {
            // Comparar el correo obtenido de Microsoft con el correo del usuario
            var correoMicrosoft = contexto.InfoUsuarioMicrosoft.Correo.Trim().ToLowerInvariant();
            var correoUsuario = contexto.Usuario.Correo.Trim().ToLowerInvariant();

            if (correoMicrosoft != correoUsuario)
            {
                _logger.LogError(
                    "El correo autenticado no coincide. Correo original: {CorreoOriginal}, Correo recibido: {CorreoRecibido}",
                    correoUsuario,
                    correoMicrosoft);
                    
                contexto.AgregarError("El correo autenticado no coincide con el correo del usuario.");
                return Task.CompletedTask;
            }

            _logger.LogInformation("Correo validado correctamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al validar correo");
            contexto.AgregarError("Error al validar correo. Intente nuevamente.");
        }

        return Task.CompletedTask;
    }
}
