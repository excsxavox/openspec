using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Servicio para construir URLs de OAuth según el tipo de usuario
/// </summary>
public class ConstruitorUrlOAuthServicio : IConstruitorUrlOAuthServicio
{
    private readonly IProveedorConfiguracionOAuth _proveedorConfig;
    private readonly ILogger<ConstruitorUrlOAuthServicio> _logger;

    public ConstruitorUrlOAuthServicio(
        IProveedorConfiguracionOAuth proveedorConfig,
        ILogger<ConstruitorUrlOAuthServicio> logger)
    {
        _proveedorConfig = proveedorConfig;
        _logger = logger;
    }

    public string ConstruirUrl(int tipoUsuario, string state, string nonce, string? codeChallenge = null)
    {
        try
        {
            if (tipoUsuario == 1) // INTERNO - Entra ID (Azure AD)
            {
                return ConstruirUrlEntraId(state, nonce, codeChallenge).GetAwaiter().GetResult();
            }
            else if (tipoUsuario == 2) // EXTERNO - Entra External ID (B2C)
            {
                return ConstruirUrlEntraB2c(state, nonce, codeChallenge).GetAwaiter().GetResult();
            }
            else
            {
                throw new ArgumentException($"Tipo de usuario no válido: {tipoUsuario}");
            }
        }
        catch (Exception ex)
        {   
            throw new ValidacionDominioExcepcion($"Error al construir URL OAuth para tipo: {tipoUsuario}");
        }
    }

    private async Task<string> ConstruirUrlEntraId(string state, string nonce, string? codeChallenge = null)
    {
        var config = await _proveedorConfig.ObtenerConfiguracionInternaAsync();

        if (string.IsNullOrEmpty(config.TenantId) || string.IsNullOrEmpty(config.ClientId) || string.IsNullOrEmpty(config.RedirectUri))
        {
            throw new InvalidOperationException("Configuración OAuth Interno incompleta");
        }

        var scope = "openid profile email";
        var responseType = "code";
        var responseMode = "query";

        var url = $"https://login.microsoftonline.com/{config.TenantId}/oauth2/v2.0/authorize?" +
                  $"client_id={Uri.EscapeDataString(config.ClientId)}&" +
                  $"response_type={responseType}&" +
                  $"redirect_uri={Uri.EscapeDataString(config.RedirectUri)}&" +
                  $"response_mode={responseMode}&" +
                  $"scope={Uri.EscapeDataString(scope)}&" +
                  $"state={Uri.EscapeDataString(state)}&" +
                  $"nonce={Uri.EscapeDataString(nonce)}";

        // Agregar PKCE si está disponible
        if (!string.IsNullOrEmpty(codeChallenge))
        {
            url += $"&code_challenge={Uri.EscapeDataString(codeChallenge)}&code_challenge_method=S256";
            _logger.LogInformation("PKCE habilitado para Entra ID (code_challenge agregado)");
        }

        _logger.LogInformation("URL de Entra ID construida para usuario INTERNO");
        return url;
    }

    private async Task<string> ConstruirUrlEntraB2c(string state, string nonce, string? codeChallenge = null)
    {
        var config = await _proveedorConfig.ObtenerConfiguracionExternaAsync();

        if (string.IsNullOrEmpty(config.TenantName) || string.IsNullOrEmpty(config.TenantId) || 
            string.IsNullOrEmpty(config.ClientId) || string.IsNullOrEmpty(config.RedirectUri))
        {
            throw new InvalidOperationException("Configuración OAuth Externo incompleta");
        }

        var scope = "openid";
        var responseType = "code";

        // URL para Microsoft Entra External ID (CIAM)
        // Formato: https://{tenantName}.ciamlogin.com/{tenantId}/oauth2/v2.0/authorize
        var url = $"https://{config.TenantName}.ciamlogin.com/{config.TenantId}/oauth2/v2.0/authorize?" +
                  $"client_id={Uri.EscapeDataString(config.ClientId)}&" +
                  $"response_type={responseType}&" +
                  $"redirect_uri={Uri.EscapeDataString(config.RedirectUri)}&" +
                  $"scope={Uri.EscapeDataString(scope)}&" +
                  $"state={Uri.EscapeDataString(state)}&" +
                  $"nonce={Uri.EscapeDataString(nonce)}&" +
                  $"prompt=login";

        // Agregar PKCE si está disponible
        if (!string.IsNullOrEmpty(codeChallenge))
        {
            url += $"&code_challenge={Uri.EscapeDataString(codeChallenge)}&code_challenge_method=S256";
            _logger.LogInformation("PKCE habilitado para Entra External ID (code_challenge agregado)");
        }

        _logger.LogInformation("URL de Entra External ID (CIAM) construida para usuario EXTERNO");
        return url;
    }
}
