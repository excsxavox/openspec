using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Servicio para construir URLs de OAuth según el tipo de usuario
/// </summary>
public class ConstruitorUrlOAuthServicio : IConstruitorUrlOAuthServicio
{
    private readonly IProveedorConfiguracionOAuth _proveedorConfig;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del servicio constructor de URLs OAuth
    /// </summary>
    /// <param name="proveedorConfig">Proveedor de configuración OAuth</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ConstruitorUrlOAuthServicio(
        IProveedorConfiguracionOAuth proveedorConfig,
        ILoggerPort logger)
    {
        _proveedorConfig = proveedorConfig;
        _logger = logger;
    }

    /// <summary>
    /// Construye la URL de autorización OAuth con soporte para PKCE según el tipo de usuario
    /// </summary>
    /// <param name="tipoUsuario">Tipo de usuario: 1=INTERNO (Entra ID), 2=EXTERNO (B2C)</param>
    /// <param name="state">State único para protección CSRF</param>
    /// <param name="nonce">Nonce para prevenir replay attacks</param>
    /// <param name="codeChallenge">Code challenge para PKCE (opcional)</param>
    /// <param name="loginHint">Correo electrónico para prellenar el campo de login (opcional)</param>
    /// <returns>URL completa de autorización OAuth</returns>
    public string ConstruirUrl(int tipoUsuario, string state, string nonce, string? codeChallenge = null, string? loginHint = null)
    {
        try
        {
            if (tipoUsuario == 1) // INTERNO - Entra ID (Azure AD)
            {
                return ConstruirUrlEntraId(state, nonce, codeChallenge, loginHint).GetAwaiter().GetResult();
            }
            else if (tipoUsuario == 2) // EXTERNO - Entra External ID (B2C)
            {
                return ConstruirUrlEntraB2c(state, nonce, codeChallenge, loginHint).GetAwaiter().GetResult();
            }
            else
            {
                throw new ArgumentException($"Tipo de usuario no válido: {tipoUsuario}");
            }
        }
        catch (Exception ex)
        {
            _logger.Error($"Error al construir URL OAuth para tipo: {tipoUsuario}", ex);
            throw new ValidacionDominioExcepcion($"Error al construir URL OAuth para tipo: {tipoUsuario}");
        }
    }

    private async Task<string> ConstruirUrlEntraId(string state, string nonce, string? codeChallenge = null, string? loginHint = null)
    {
        var config = await _proveedorConfig.ObtenerConfiguracionInternaAsync();

        if (string.IsNullOrEmpty(config.TenantId) || string.IsNullOrEmpty(config.ClientId) || string.IsNullOrEmpty(config.RedirectUri))
        {
            throw new InvalidOperationException("Configuración OAuth Interno incompleta");
        }

        var parametros = new ParametrosUrlOAuth
        {
            BaseUrl = $"https://login.microsoftonline.com/{config.TenantId}/oauth2/v2.0/authorize",
            ClientId = config.ClientId,
            RedirectUri = config.RedirectUri,
            Scope = "openid profile email",
            State = state,
            Nonce = nonce,
            Prompt = "select_account",
            ResponseMode = "query",
            CodeChallenge = codeChallenge,
            LoginHint = loginHint
        };

        return ConstruirUrlOAuth(parametros);
    }

    /// <summary>
    /// Construye la URL de autorización OAuth para usuarios externos (Entra External ID / B2C)
    /// </summary>
    /// <param name="state">State único para protección CSRF</param>
    /// <param name="nonce">Nonce para prevenir replay attacks</param>
    /// <param name="codeChallenge">Code challenge para PKCE (opcional)</param>
    /// <param name="loginHint">Correo electrónico para prellenar el campo de login (opcional)</param>
    /// <returns>URL completa de autorización OAuth para Entra External ID</returns>
    private async Task<string> ConstruirUrlEntraB2c(string state, string nonce, string? codeChallenge = null, string? loginHint = null)
    {
        var config = await _proveedorConfig.ObtenerConfiguracionExternaAsync();

        if (string.IsNullOrEmpty(config.TenantName) || string.IsNullOrEmpty(config.TenantId) || 
            string.IsNullOrEmpty(config.ClientId) || string.IsNullOrEmpty(config.RedirectUri))
        {
            throw new InvalidOperationException("Configuración OAuth Externo incompleta");
        }

        // URL para Microsoft Entra External ID (CIAM)
        // Formato: https://{tenantName}.ciamlogin.com/{tenantId}/oauth2/v2.0/authorize
        var parametros = new ParametrosUrlOAuth
        {
            BaseUrl = $"https://{config.TenantName}.ciamlogin.com/{config.TenantId}/oauth2/v2.0/authorize",
            ClientId = config.ClientId,
            RedirectUri = config.RedirectUri,
            Scope = "openid",
            State = state,
            Nonce = nonce,
            Prompt = "login",
            ResponseMode = null,
            CodeChallenge = codeChallenge,
            LoginHint = loginHint
        };

        return ConstruirUrlOAuth(parametros);
    }

    /// <summary>
    /// Construye la URL de autorización OAuth con los parámetros proporcionados
    /// </summary>
    /// <param name="parametros">Parámetros para construir la URL OAuth</param>
    /// <returns>URL completa de autorización OAuth</returns>
    private static string ConstruirUrlOAuth(ParametrosUrlOAuth parametros)
    {
        var url = $"{parametros.BaseUrl}?" +
                  $"client_id={Uri.EscapeDataString(parametros.ClientId)}&" +
                  $"response_type=code&" +
                  $"redirect_uri={Uri.EscapeDataString(parametros.RedirectUri)}&" +
                  $"scope={Uri.EscapeDataString(parametros.Scope)}&" +
                  $"state={Uri.EscapeDataString(parametros.State)}&" +
                  $"nonce={Uri.EscapeDataString(parametros.Nonce)}&" +
                  $"prompt={parametros.Prompt}";

        // Agregar response_mode si está disponible
        if (!string.IsNullOrWhiteSpace(parametros.ResponseMode))
        {
            url += $"&response_mode={parametros.ResponseMode}";
        }

        // Agregar login_hint si está disponible
        if (!string.IsNullOrWhiteSpace(parametros.LoginHint))
        {
            url += $"&login_hint={Uri.EscapeDataString(parametros.LoginHint)}";
        }

        // Agregar PKCE si está disponible
        if (!string.IsNullOrEmpty(parametros.CodeChallenge))
        {
            url += $"&code_challenge={Uri.EscapeDataString(parametros.CodeChallenge)}&code_challenge_method=S256";
        }

        return url;
    }
}
