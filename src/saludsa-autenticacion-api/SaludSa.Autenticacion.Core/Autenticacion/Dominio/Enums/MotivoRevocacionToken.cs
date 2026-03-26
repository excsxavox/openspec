namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Enums;

/// <summary>
/// Motivos de revocación de un refresh token
/// </summary>
public enum MotivoRevocacionToken
{
    /// <summary>
    /// Token revocado por logout del usuario
    /// </summary>
    Logout,

    /// <summary>
    /// Token revocado por rotación (se generó uno nuevo)
    /// </summary>
    Rotation,

    /// <summary>
    /// Token revocado por evento de seguridad
    /// </summary>
    SecurityEvent
}
