using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que intercambia el código OAuth por tokens de Microsoft
/// y obtiene la información del usuario
/// </summary>
public class IntercambiarTokenMicrosoftHandler : CallbackHandler
{
    private readonly IServicioIntercambioToken _servicioIntercambioToken;
    private readonly ILogger<IntercambiarTokenMicrosoftHandler> _logger;

    /// <summary>
    /// Constructor del handler
    /// </summary>
    /// <param name="servicioIntercambioToken">Servicio para intercambiar código por tokens de Microsoft</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public IntercambiarTokenMicrosoftHandler(
        IServicioIntercambioToken servicioIntercambioToken,
        ILogger<IntercambiarTokenMicrosoftHandler> logger)
    {
        _servicioIntercambioToken = servicioIntercambioToken;
        _logger = logger;
    }

    /// <summary>
    /// Intercambia el código OAuth por tokens de Microsoft y obtiene información del usuario
    /// </summary>
    /// <param name="contexto">Contexto compartido del callback OAuth</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o no hay sesión, saltar este handler
        if (contexto.TieneErrores || contexto.SesionOAuth == null)
        {
            return;
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Intercambiando código OAuth por token de Microsoft");
        }

        try
        {
            // 1. Intercambiar código por token con PKCE
            var tokenMicrosoft = await _servicioIntercambioToken.IntercambiarCodigoPorTokenAsync(
                contexto.Solicitud.Code,
                contexto.SesionOAuth.EsInterno,
                contexto.SesionOAuth.RedirectUri,
                contexto.SesionOAuth.CodeVerifier);

            contexto.TokenMicrosoft = tokenMicrosoft;
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Token de Microsoft obtenido exitosamente con PKCE");
            }

            // 2. Obtener información del usuario
            InfoUsuarioMicrosoftRespuesta infoUsuario;
            
            if (!contexto.SesionOAuth.EsInterno && !string.IsNullOrEmpty(tokenMicrosoft.IdToken))
            {
                // Para usuarios externos (CIAM), decodificar el ID token
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Decodificando ID token para usuario externo (CIAM)");
                }
                infoUsuario = DecodificarIdToken(tokenMicrosoft.IdToken);
            }
            else
            {
                // Para usuarios internos, llamar a Microsoft Graph
                infoUsuario = await _servicioIntercambioToken.ObtenerInfoUsuarioAsync(
                    tokenMicrosoft.AccessToken,
                    contexto.SesionOAuth.EsInterno);
            }

            contexto.InfoUsuarioMicrosoft = infoUsuario;
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var correo = infoUsuario.Correo;
                _logger.LogInformation("Información de usuario obtenida: {Correo}", correo);
            }
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al intercambiar código o obtener info de usuario");
            }
            contexto.AgregarError("Error al comunicarse con Microsoft. Intente nuevamente.");
        }
    }

    /// <summary>
    /// Decodifica el ID token JWT para extraer la información del usuario (CIAM)
    /// </summary>
    /// <param name="idToken">ID token JWT de Microsoft</param>
    /// <returns>Información del usuario extraída del token</returns>
    /// <exception cref="InvalidOperationException">Si hay error al procesar el ID token</exception>
    private InfoUsuarioMicrosoftRespuesta DecodificarIdToken(string idToken)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler();
            var token = handler.ReadJwtToken(idToken);

            // Log de todos los claims para debugging
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var claims = string.Join(", ", token.Claims.Select(c => $"{c.Type}={c.Value}"));
                _logger.LogInformation("Claims en ID token: {Claims}", claims);
            }

            // En CIAM, el email puede venir en diferentes claims
            var email = token.Claims.FirstOrDefault(c => 
                c.Type == "email" || 
                c.Type == "emails" || 
                c.Type == "preferred_username" ||
                c.Type == ClaimTypes.Email ||
                c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")?.Value
                ?? string.Empty;

            var givenName = token.Claims.FirstOrDefault(c => 
                c.Type == "given_name" || 
                c.Type == ClaimTypes.GivenName ||
                c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname")?.Value 
                ?? string.Empty;

            var familyName = token.Claims.FirstOrDefault(c => 
                c.Type == "family_name" || 
                c.Type == ClaimTypes.Surname ||
                c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/surname")?.Value 
                ?? string.Empty;

            var name = token.Claims.FirstOrDefault(c => 
                c.Type == "name" || 
                c.Type == ClaimTypes.Name ||
                c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name")?.Value 
                ?? $"{givenName} {familyName}".Trim();

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("ID token decodificado - Email: {Email}, Nombre: {Name}", email, name);
            }

            return new InfoUsuarioMicrosoftRespuesta(
                email,
                name,
                token.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == "oid")?.Value
            );
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al decodificar ID token");
            }
            throw new InvalidOperationException("Error al procesar ID token de CIAM", ex);
        }
    }
}
