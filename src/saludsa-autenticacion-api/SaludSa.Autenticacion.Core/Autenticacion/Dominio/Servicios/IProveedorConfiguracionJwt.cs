namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

/// <summary>
/// Proveedor de configuración JWT que obtiene valores desde Azure Key Vault
/// </summary>
public interface IProveedorConfiguracionJwt
{
    /// <summary>
    /// Obtiene la clave secreta JWT desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Clave secreta JWT</returns>
    Task<string> ObtenerSecretKeyAsync();

    /// <summary>
    /// Obtiene los minutos de expiración del Access Token desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Minutos de expiración del Access Token</returns>
    Task<int> ObtenerAccessTokenExpirationMinutesAsync();

    /// <summary>
    /// Obtiene el Issuer del token JWT desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Issuer del token JWT</returns>
    Task<string> ObtenerIssuerAsync();

    /// <summary>
    /// Obtiene el Audience del token JWT desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Audience del token JWT</returns>
    Task<string> ObtenerAudienceAsync();

    /// <summary>
    /// Obtiene los minutos de expiración del Refresh Token desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Minutos de expiración del Refresh Token</returns>
    Task<int> ObtenerRefreshTokenExpirationMinutesAsync();

    /// <summary>
    /// Obtiene los minutos de expiración de la sesión desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Minutos de expiración de la sesión</returns>
    Task<int> ObtenerSessionExpirationMinutesAsync();
}
