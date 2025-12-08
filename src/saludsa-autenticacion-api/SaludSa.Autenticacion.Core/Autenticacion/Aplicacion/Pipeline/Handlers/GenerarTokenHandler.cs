using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.Pipeline.Handlers;

/// <summary>
/// Handler que genera los tokens JWT internos (access y refresh)
/// y los guarda en Redis
/// </summary>
public class GenerarTokenHandler : CallbackHandler
{
    private readonly IServicioGeneradorToken _servicioGeneradorToken;
    private readonly IServicioEstadoOAuth _servicioEstadoOAuth;
    private readonly ILogger<GenerarTokenHandler> _logger;

    public GenerarTokenHandler(
        IServicioGeneradorToken servicioGeneradorToken,
        IServicioEstadoOAuth servicioEstadoOAuth,
        ILogger<GenerarTokenHandler> logger)
    {
        _servicioGeneradorToken = servicioGeneradorToken;
        _servicioEstadoOAuth = servicioEstadoOAuth;
        _logger = logger;
    }

    protected override async Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
    {
        // Si hay errores previos o faltan datos, saltar este handler
        if (contexto.TieneErrores || 
            contexto.Usuario == null || 
            contexto.InfoUsuarioMicrosoft == null)
        {
            return;
        }

        _logger.LogInformation("Generando tokens JWT para usuario: {IdUsuario}", contexto.Usuario.IdUsuario);

        try
        {
            // 1. Generar access token
            var accessToken = _servicioGeneradorToken.GenerarAccessToken(
                contexto.Usuario.IdUsuario,
                contexto.Usuario.Correo,
                contexto.Usuario.TipoUsuario,
                contexto.Usuario.IdEmpresa,
                contexto.InfoUsuarioMicrosoft.NombreCompleto ?? contexto.Usuario.NombreCompleto);

            contexto.AccessToken = accessToken;

            // 2. Generar refresh token
            var refreshToken = _servicioGeneradorToken.GenerarRefreshToken();
            contexto.RefreshToken = refreshToken;

            // 3. Guardar refresh token en Redis
            await _servicioEstadoOAuth.GuardarRefreshTokenAsync(
                refreshToken,
                contexto.Usuario.IdUsuario,
                TimeSpan.FromDays(30), // 30 días de validez
                cancellationToken);

            _logger.LogInformation("Tokens JWT generados y almacenados exitosamente para usuario: {IdUsuario}", 
                contexto.Usuario.IdUsuario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar o guardar tokens");
            contexto.AgregarError("Error al generar tokens. Intente nuevamente.");
        }
    }
}
