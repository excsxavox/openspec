namespace SaludSa.Compartido.Aplicacion.Abstracciones;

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
    /// Obtiene el Issuer del token JWT desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Issuer del token JWT</returns>
    Task<string> ObtenerIssuerAsync();

    /// <summary>
    /// Obtiene el Audience del token JWT desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Audience del token JWT</returns>
    Task<string> ObtenerAudienceAsync();
}
