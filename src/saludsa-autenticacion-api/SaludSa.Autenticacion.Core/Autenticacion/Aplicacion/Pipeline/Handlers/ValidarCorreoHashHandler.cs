using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que valida que el correo de Microsoft coincida con el hash original
/// </summary>
public class ValidarCorreoHashHandler : CallbackHandler
{
    private readonly IServicioHash _servicioHash;
    private readonly ILogger<ValidarCorreoHashHandler> _logger;

    public ValidarCorreoHashHandler(
        IServicioHash servicioHash,
        ILogger<ValidarCorreoHashHandler> logger)
    {
        _servicioHash = servicioHash;
        _logger = logger;
    }

    protected override Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos, saltar este handler
        if (contexto.TieneErrores || 
            contexto.SesionOAuth == null || 
            contexto.InfoUsuarioMicrosoft == null)
        {
            return Task.CompletedTask;
        }

        _logger.LogInformation("Validando que el correo de Microsoft coincida con el hash original");

        try
        {
            // Calcular hash del correo obtenido de Microsoft
            var correoNormalizado = contexto.InfoUsuarioMicrosoft.Correo.ToLowerInvariant();
            var hashCorreoMicrosoft = _servicioHash.GenerarSha256(correoNormalizado);
            contexto.HashCorreoCalculado = hashCorreoMicrosoft;

            // Comparar con el hash original de la sesión
            if (hashCorreoMicrosoft != contexto.SesionOAuth.HashCorreo)
            {
                _logger.LogError(
                    "El correo autenticado no coincide. Hash original: {HashOriginal}, Hash recibido: {HashRecibido}",
                    contexto.SesionOAuth.HashCorreo,
                    hashCorreoMicrosoft);
                    
                contexto.AgregarError("El correo autenticado no coincide con el original.");
                return Task.CompletedTask;
            }

            _logger.LogInformation("Hash de correo validado correctamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al validar hash de correo");
            contexto.AgregarError("Error al validar correo. Intente nuevamente.");
        }

        return Task.CompletedTask;
    }
}
