namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

/// <summary>
/// Provee la configuración de OAuth necesaria para autenticación
/// </summary>
public interface IProveedorConfiguracionOAuth
{
    /// <summary>
    /// Obtiene la configuración OAuth para usuarios internos
    /// </summary>
    Task<ConfiguracionOAuthInterno> ObtenerConfiguracionInternaAsync();

    /// <summary>
    /// Obtiene la configuración OAuth para usuarios externos
    /// </summary>
    Task<ConfiguracionOAuthExterno> ObtenerConfiguracionExternaAsync();
}

/// <summary>
/// Configuración OAuth para usuarios internos (Entra ID)
/// </summary>
public record ConfiguracionOAuthInterno(
    string TenantId,
    string ClientId,
    string ClientSecret,
    string RedirectUri,
    string TokenEndpoint,
    string UserInfoEndpoint
);

/// <summary>
/// Configuración OAuth para usuarios externos (Entra External ID / B2C)
/// </summary>
public record ConfiguracionOAuthExterno(
    string TenantName,
    string TenantId,
    string PolicyName,
    string ClientId,
    string ClientSecret,
    string RedirectUri,
    string TokenEndpoint,
    string UserInfoEndpoint
);

