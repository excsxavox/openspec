using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que valida que el correo de Microsoft coincida con el correo enviado en la solicitud inicial
/// </summary>
public class ValidarCorreoHashHandler : CallbackHandler
{
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del handler
    /// </summary>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ValidarCorreoHashHandler(
        ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Valida que el correo de Microsoft coincida con el correo enviado en la solicitud inicial
    /// </summary>
    /// <param name="contexto">Contexto compartido del callback OAuth</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    protected override Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos, saltar este handler
        if (contexto.TieneErrores || 
            contexto.SesionOAuth == null || 
            contexto.InfoUsuarioMicrosoft == null)
        {
            return Task.CompletedTask;
        }

        try
        {
            // Validar que el correo de la sesión no esté vacío (compatibilidad hacia atrás)
            if (string.IsNullOrWhiteSpace(contexto.SesionOAuth.Correo))
            {
                contexto.AgregarError("Sesión de autenticación inválida. Por favor, inicie sesión nuevamente.");
                return Task.CompletedTask;
            }

            // Comparar el correo obtenido de Microsoft con el correo enviado en la solicitud inicial
            var correoMicrosoft = contexto.InfoUsuarioMicrosoft.Correo.Trim().ToLowerInvariant();
            var correoSolicitud = contexto.SesionOAuth.Correo.Trim().ToLowerInvariant();

            if (correoMicrosoft != correoSolicitud)
            {
                contexto.AgregarError("El correo autenticado no coincide con el correo de la solicitud inicial.");
                return Task.CompletedTask;
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al validar correo en callback OAuth", ex);
            contexto.AgregarError("Ocurrió un error inesperado. Contacte con soporte.");
        }

        return Task.CompletedTask;
    }
}
