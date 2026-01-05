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

            // Cargar nombres de secretos desde configuración (requeridos)
            var tenantIdSecretName = _configuration["OAuth:Interno:KeyVaultSecrets:TenantId"];
            var clientIdSecretName = _configuration["OAuth:Interno:KeyVaultSecrets:ClientId"];
            var clientSecretName = _configuration["OAuth:Interno:KeyVaultSecrets:ClientSecret"];

            if (string.IsNullOrEmpty(tenantIdSecretName) || string.IsNullOrEmpty(clientIdSecretName) || string.IsNullOrEmpty(clientSecretName))
            {
                throw new InvalidOperationException("Configuración OAuth Interno incompleta: faltan nombres de secretos de KeyVault");
            }

            // Cargar desde Key Vault
            var tenantId = await _servicioKeyVault.ObtenerSecretoAsync(tenantIdSecretName);
            var clientId = await _servicioKeyVault.ObtenerSecretoAsync(clientIdSecretName);
            var clientSecret = await _servicioKeyVault.ObtenerSecretoAsync(clientSecretName);

            // RedirectUri viene de appsettings (requerido)
            var redirectUri = _configuration["OAuth:Interno:RedirectUri"];
            if (string.IsNullOrEmpty(redirectUri))
            {
                throw new InvalidOperationException("Configuración OAuth Interno incompleta: falta RedirectUri");
            }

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

            // Cargar nombres de secretos desde configuración (requeridos)
            var tenantNameSecretName = _configuration["OAuth:Externo:KeyVaultSecrets:TenantName"];
            var tenantIdSecretName = _configuration["OAuth:Externo:KeyVaultSecrets:TenantId"];
            var clientIdSecretName = _configuration["OAuth:Externo:KeyVaultSecrets:ClientId"];
            var clientSecretName = _configuration["OAuth:Externo:KeyVaultSecrets:ClientSecret"];

            if (string.IsNullOrEmpty(tenantNameSecretName) || string.IsNullOrEmpty(tenantIdSecretName) || 
                string.IsNullOrEmpty(clientIdSecretName) || string.IsNullOrEmpty(clientSecretName))
            {
                throw new InvalidOperationException("Configuración OAuth Externo incompleta: faltan nombres de secretos de KeyVault");
            }

            // Cargar desde Key Vault
            var tenantName = await _servicioKeyVault.ObtenerSecretoAsync(tenantNameSecretName);
            var tenantId = await _servicioKeyVault.ObtenerSecretoAsync(tenantIdSecretName);
            var clientId = await _servicioKeyVault.ObtenerSecretoAsync(clientIdSecretName);
            var clientSecret = await _servicioKeyVault.ObtenerSecretoAsync(clientSecretName);

            // Valores que vienen de appsettings (requeridos)
            var policyName = _configuration["OAuth:Externo:PolicyName"];
            var redirectUri = _configuration["OAuth:Externo:RedirectUri"];

            if (string.IsNullOrEmpty(policyName))
            {
                throw new InvalidOperationException("Configuración OAuth Externo incompleta: falta PolicyName");
            }

            if (string.IsNullOrEmpty(redirectUri))
            {
                throw new InvalidOperationException("Configuración OAuth Externo incompleta: falta RedirectUri");
            }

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

