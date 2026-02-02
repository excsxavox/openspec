namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Enums;

/// <summary>
/// Motivos de finalización de una sesión
/// </summary>
public enum MotivoFinalizacionSesion
{
    /// <summary>
    /// Sesión finalizada por logout del usuario
    /// </summary>
    Logout,

    /// <summary>
    /// Sesión finalizada por timeout (expiración)
    /// </summary>
    Timeout,

    /// <summary>
    /// Sesión finalizada por evento de seguridad
    /// </summary>
    SecurityEvent
}
