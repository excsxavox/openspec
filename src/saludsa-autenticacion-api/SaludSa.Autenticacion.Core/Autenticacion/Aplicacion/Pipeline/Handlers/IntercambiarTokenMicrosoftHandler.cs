using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que intercambia el código OAuth por tokens de Microsoft
/// y obtiene la información del usuario
/// </summary>
public class IntercambiarTokenMicrosoftHandler : CallbackHandler
{
    private readonly IServicioIntercambioToken _servicioIntercambioToken;
    private readonly ILogger<IntercambiarTokenMicrosoftHandler> _logger;

    public IntercambiarTokenMicrosoftHandler(
        IServicioIntercambioToken servicioIntercambioToken,
        ILogger<IntercambiarTokenMicrosoftHandler> logger)
    {
        _servicioIntercambioToken = servicioIntercambioToken;
        _logger = logger;
    }

    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o no hay sesión, saltar este handler
        if (contexto.TieneErrores || contexto.SesionOAuth == null)
        {
            return;
        }

        _logger.LogInformation("Intercambiando código OAuth por token de Microsoft");

        try
        {
            // 1. Intercambiar código por token con PKCE
            var tokenMicrosoft = await _servicioIntercambioToken.IntercambiarCodigoPorTokenAsync(
                contexto.Solicitud.Code,
                contexto.SesionOAuth.EsInterno,
                contexto.SesionOAuth.RedirectUri,
                contexto.SesionOAuth.CodeVerifier);

            contexto.TokenMicrosoft = tokenMicrosoft;
            _logger.LogInformation("Token de Microsoft obtenido exitosamente con PKCE");

            // 2. Obtener información del usuario desde Microsoft
            var infoUsuario = await _servicioIntercambioToken.ObtenerInfoUsuarioAsync(
                tokenMicrosoft.AccessToken,
                contexto.SesionOAuth.EsInterno);

            contexto.InfoUsuarioMicrosoft = infoUsuario;
            _logger.LogInformation("Información de usuario obtenida de Microsoft: {Correo}", infoUsuario.Correo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al intercambiar código o obtener info de usuario");
            contexto.AgregarError("Error al comunicarse con Microsoft. Intente nuevamente.");
        }
    }
}
