namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Enums;

/// <summary>
/// Tipos de eventos de auditoría del sistema de autenticación
/// </summary>
public enum TipoEventoAuditoria
{
    /// <summary>
    /// Autenticación exitosa
    /// </summary>
    LoginSuccess,

    /// <summary>
    /// Autenticación fallida
    /// </summary>
    LoginFailed,

    /// <summary>
    /// Token refrescado exitosamente
    /// </summary>
    TokenRefreshSuccess,

    /// <summary>
    /// Intento de refrescar token fallido
    /// </summary>
    TokenRefreshFailed,

    /// <summary>
    /// Cierre de sesión exitoso
    /// </summary>
    LogoutSuccess,

    /// <summary>
    /// Intento de logout sin sesión activa
    /// </summary>
    LogoutWithoutActiveSession
}
