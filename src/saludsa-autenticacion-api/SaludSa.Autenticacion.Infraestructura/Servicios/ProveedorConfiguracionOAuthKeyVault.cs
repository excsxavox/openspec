using Microsoft.Extensions.Configuration;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Logging.KeyVault;

namespace SaludSa.Autenticacion.Infraestructura.Servicios;

/// <summary>
/// Implementación que provee configuración OAuth desde Azure Key Vault
/// </summary>
public class ProveedorConfiguracionOAuthKeyVault : IProveedorConfiguracionOAuth
{
    private readonly IServicioKeyVault _servicioKeyVault;
    private readonly IConfiguration _configuration;
    private ConfiguracionOAuthInterno? _configInterna;
    private ConfiguracionOAuthExterno? _configExterna;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public ProveedorConfiguracionOAuthKeyVault(
        IServicioKeyVault servicioKeyVault,
        IConfiguration configuration)
    {
        _servicioKeyVault = servicioKeyVault;
        _configuration = configuration;
    }

    public async Task<ConfiguracionOAuthInterno> ObtenerConfiguracionInternaAsync()
    {
        if (_configInterna != null)
            return _configInterna;

        await _semaphore.WaitAsync();
        try
        {
            if (_configInterna != null)
                return _configInterna;

            // Cargar desde Key Vault
            var tenantId = await _servicioKeyVault.ObtenerSecretoAsync("AffinityV2--NextiId--TenantId");
            var clientId = await _servicioKeyVault.ObtenerSecretoAsync("AffinityV2--NextiId--ClientId");
            var clientSecret = await _servicioKeyVault.ObtenerSecretoAsync("AffinityV2--NextiId--ClientSecret");

            // RedirectUri viene de appsettings
            var redirectUri = _configuration["OAuth:Interno:RedirectUri"] 
                ?? "http://localhost:4200/auth/callback";

            var tokenEndpoint = $"https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/token";
            var userInfoEndpoint = "https://graph.microsoft.com/v1.0/me";

            _configInterna = new ConfiguracionOAuthInterno(
                tenantId,
                clientId,
                clientSecret,
                redirectUri,
                tokenEndpoint,
                userInfoEndpoint
            );

            return _configInterna;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<ConfiguracionOAuthExterno> ObtenerConfiguracionExternaAsync()
    {
        if (_configExterna != null)
            return _configExterna;

        await _semaphore.WaitAsync();
        try
        {
            if (_configExterna != null)
                return _configExterna;

            // Cargar desde Key Vault
            var tenantName = await _servicioKeyVault.ObtenerSecretoAsync("AffinityV2--ExternalId--TenantName");
            var tenantId = await _servicioKeyVault.ObtenerSecretoAsync("AffinityV2--ExternalId--TenantId");
            var clientId = await _servicioKeyVault.ObtenerSecretoAsync("AffinityV2--ExternalId--ClientId");
            var clientSecret = await _servicioKeyVault.ObtenerSecretoAsync("AffinityV2--ExternalId--ClientSecret");

            // Valores que vienen de appsettings
            var policyName = _configuration["OAuth:Externo:PolicyName"] ?? "B2C_1_signupsignin";
            var redirectUri = _configuration["OAuth:Externo:RedirectUri"] 
                ?? "http://localhost:4200/auth/callback";

            // Construir endpoints para Microsoft Entra External ID (CIAM)
            // Usa ciamlogin.com y el GUID del tenant
            var tokenEndpoint = $"https://{tenantName}.ciamlogin.com/{tenantId}/oauth2/v2.0/token";
            
            // Para CIAM, el userinfo no está disponible directamente
            // La información del usuario viene en el ID token o usando Microsoft Graph
            var userInfoEndpoint = $"https://graph.microsoft.com/v1.0/me";

            _configExterna = new ConfiguracionOAuthExterno(
                tenantName,
                tenantId,
                policyName,
                clientId,
                clientSecret,
                redirectUri,
                tokenEndpoint,
                userInfoEndpoint
            );

            return _configExterna;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}

