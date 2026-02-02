using SaludSa.Compartido.Aplicacion.Abstracciones;

namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

/// <summary>
/// Proveedor de configuración JWT que obtiene valores desde Azure Key Vault.
/// Extiende la interfaz compartida con métodos adicionales específicos del microservicio de autenticación.
/// </summary>
public interface IProveedorConfiguracionJwt : SaludSa.Compartido.Aplicacion.Abstracciones.IProveedorConfiguracionJwt
{
    /// <summary>
    /// Obtiene los minutos de expiración del Access Token desde Azure Key Vault con caché en memoria
    /// </summary>
    /// <returns>Minutos de expiración del Access Token</returns>
    Task<int> ObtenerAccessTokenExpirationMinutesAsync();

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
