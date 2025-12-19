using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Servicio para construir URLs de OAuth según el tipo de usuario
/// </summary>
public class ConstruitorUrlOAuthServicio : IConstruitorUrlOAuthServicio
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<ConstruitorUrlOAuthServicio> _logger;

    public ConstruitorUrlOAuthServicio(
        IConfiguration configuration,
        ILogger<ConstruitorUrlOAuthServicio> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public string ConstruirUrl(int tipoUsuario, string state, string nonce, string? codeChallenge = null)
    {
        try
        {
            if (tipoUsuario == 1) // INTERNO - Entra ID (Azure AD)
            {
                return ConstruirUrlEntraId(state, nonce, codeChallenge);
            }
            else if (tipoUsuario == 2) // EXTERNO - Entra External ID (B2C)
            {
                return ConstruirUrlEntraB2c(state, nonce, codeChallenge);
            }
            else
            {
                throw new ArgumentException($"Tipo de usuario no válido: {tipoUsuario}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al construir URL OAuth para tipo: {Tipo}", tipoUsuario);
            throw;
        }
    }

    private string ConstruirUrlEntraId(string state, string nonce, string? codeChallenge = null)
    {
        var tenantId = _configuration["OAuth:Interno:TenantId"]
            ?? throw new InvalidOperationException("OAuth:Interno:TenantId no configurado");
        
        var clientId = _configuration["OAuth:Interno:ClientId"]
            ?? throw new InvalidOperationException("OAuth:Interno:ClientId no configurado");
        
        var redirectUri = _configuration["OAuth:Interno:RedirectUri"]
            ?? throw new InvalidOperationException("OAuth:Interno:RedirectUri no configurado");

        var scope = "openid profile email";
        var responseType = "code";
        var responseMode = "query";

        var url = $"https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/authorize?" +
                  $"client_id={Uri.EscapeDataString(clientId)}&" +
                  $"response_type={responseType}&" +
                  $"redirect_uri={Uri.EscapeDataString(redirectUri)}&" +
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

    private string ConstruirUrlEntraB2c(string state, string nonce, string? codeChallenge = null)
    {
        var tenantName = _configuration["OAuth:Externo:TenantName"]
            ?? throw new InvalidOperationException("OAuth:Externo:TenantName no configurado");
        
        var policyName = _configuration["OAuth:Externo:PolicyName"]
            ?? throw new InvalidOperationException("OAuth:Externo:PolicyName no configurado");
        
        var clientId = _configuration["OAuth:Externo:ClientId"]
            ?? throw new InvalidOperationException("OAuth:Externo:ClientId no configurado");
        
        var redirectUri = _configuration["OAuth:Externo:RedirectUri"]
            ?? throw new InvalidOperationException("OAuth:Externo:RedirectUri no configurado");

        var scope = "openid profile email";
        var responseType = "code";

        var url = $"https://{tenantName}.b2clogin.com/{tenantName}.onmicrosoft.com/{policyName}/oauth2/v2.0/authorize?" +
                  $"client_id={Uri.EscapeDataString(clientId)}&" +
                  $"response_type={responseType}&" +
                  $"redirect_uri={Uri.EscapeDataString(redirectUri)}&" +
                  $"scope={Uri.EscapeDataString(scope)}&" +
                  $"state={Uri.EscapeDataString(state)}&" +
                  $"nonce={Uri.EscapeDataString(nonce)}";

        // Agregar PKCE si está disponible
        if (!string.IsNullOrEmpty(codeChallenge))
        {
            url += $"&code_challenge={Uri.EscapeDataString(codeChallenge)}&code_challenge_method=S256";
            _logger.LogInformation("PKCE habilitado para Entra B2C (code_challenge agregado)");
        }

        _logger.LogInformation("URL de Entra B2C construida para usuario EXTERNO");
        return url;
    }
}
