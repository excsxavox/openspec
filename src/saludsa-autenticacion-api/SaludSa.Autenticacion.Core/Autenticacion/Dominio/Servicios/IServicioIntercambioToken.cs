namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

/// <summary>
/// Servicio del dominio para intercambiar código de autorización OAuth por tokens con el proveedor externo.
/// </summary>
public interface IServicioIntercambioToken
{
    /// <summary>
    /// Intercambia un código de autorización por un token de acceso con Microsoft (Entra ID o B2C).
    /// </summary>
    /// <param name="codigo">Código de autorización recibido del callback OAuth</param>
    /// <param name="esInterno">True si es autenticación interna (Entra ID), False si es externa (B2C)</param>
    /// <param name="redirectUri">URL de redirección usada en la solicitud original</param>
    /// <param name="codeVerifier">Code verifier para PKCE (opcional)</param>
    /// <returns>Token de acceso de Microsoft</returns>
    Task<TokenMicrosoftRespuesta> IntercambiarCodigoPorTokenAsync(
        string codigo,
        bool esInterno,
        string redirectUri,
        string? codeVerifier = null);

    /// <summary>
    /// Obtiene información del usuario desde el access token de Microsoft.
    /// </summary>
    /// <param name="accessToken">Access token de Microsoft</param>
    /// <param name="esInterno">True si es autenticación interna (Entra ID), False si es externa (B2C)</param>
    /// <returns>Información del usuario</returns>
    Task<InfoUsuarioMicrosoftRespuesta> ObtenerInfoUsuarioAsync(
        string accessToken,
        bool esInterno);
}

/// <summary>
/// Respuesta del intercambio de código por token con Microsoft.
/// </summary>
public record TokenMicrosoftRespuesta(
    string AccessToken,
    string TokenType,
    int ExpiresIn,
    string? RefreshToken,
    string? IdToken);

/// <summary>
/// Información del usuario obtenida desde Microsoft.
/// </summary>
public record InfoUsuarioMicrosoftRespuesta(
    string Correo,
    string? NombreCompleto,
    string? IdExterno);
