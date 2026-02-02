namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Enums;

/// <summary>
/// Extensiones para convertir enums de auditoría a strings para persistencia
/// </summary>
public static class ExtensionesEnumAuditoria
{
    /// <summary>
    /// Convierte TipoEventoAuditoria a string para almacenamiento
    /// </summary>
    public static string ToStringValue(this TipoEventoAuditoria tipoEvento)
    {
        return tipoEvento switch
        {
            TipoEventoAuditoria.LoginSuccess => "LOGIN_SUCCESS",
            TipoEventoAuditoria.LoginFailed => "LOGIN_FAILED",
            TipoEventoAuditoria.TokenRefreshSuccess => "TOKEN_REFRESH_SUCCESS",
            TipoEventoAuditoria.TokenRefreshFailed => "TOKEN_REFRESH_FAILED",
            TipoEventoAuditoria.LogoutSuccess => "LOGOUT_SUCCESS",
            TipoEventoAuditoria.LogoutWithoutActiveSession => "LOGOUT_WITHOUT_ACTIVE_SESSION",
            _ => throw new ArgumentOutOfRangeException(nameof(tipoEvento), tipoEvento, "Tipo de evento no válido")
        };
    }

    /// <summary>
    /// Convierte ResultadoEventoAuditoria a string para almacenamiento
    /// </summary>
    public static string ToStringValue(this ResultadoEventoAuditoria resultado)
    {
        return resultado switch
        {
            ResultadoEventoAuditoria.Exitoso => "EXITOSO",
            ResultadoEventoAuditoria.Fallido => "FALLIDO",
            ResultadoEventoAuditoria.Bloqueado => "BLOQUEADO",
            _ => throw new ArgumentOutOfRangeException(nameof(resultado), resultado, "Resultado de evento no válido")
        };
    }

    /// <summary>
    /// Convierte NivelRiesgoAuditoria a string para almacenamiento
    /// </summary>
    public static string ToStringValue(this NivelRiesgoAuditoria nivelRiesgo)
    {
        return nivelRiesgo switch
        {
            NivelRiesgoAuditoria.Bajo => "BAJO",
            NivelRiesgoAuditoria.Medio => "MEDIO",
            NivelRiesgoAuditoria.Alto => "ALTO",
            NivelRiesgoAuditoria.Critico => "CRITICO",
            _ => throw new ArgumentOutOfRangeException(nameof(nivelRiesgo), nivelRiesgo, "Nivel de riesgo no válido")
        };
    }

    /// <summary>
    /// Convierte ProveedorOAuth a string para almacenamiento
    /// </summary>
    public static string ToStringValue(this ProveedorOAuth proveedor)
    {
        return proveedor switch
        {
            ProveedorOAuth.MicrosoftEntraId => "MicrosoftEntraID",
            ProveedorOAuth.EntraId => "EntraID",
            _ => throw new ArgumentOutOfRangeException(nameof(proveedor), proveedor, "Proveedor OAuth no válido")
        };
    }

    /// <summary>
    /// Convierte MotivoRevocacionToken a string para almacenamiento
    /// </summary>
    public static string ToStringValue(this MotivoRevocacionToken motivo)
    {
        return motivo switch
        {
            MotivoRevocacionToken.Logout => "LOGOUT",
            MotivoRevocacionToken.Rotation => "ROTATION",
            MotivoRevocacionToken.SecurityEvent => "SECURITY_EVENT",
            _ => throw new ArgumentOutOfRangeException(nameof(motivo), motivo, "Motivo de revocación no válido")
        };
    }

    /// <summary>
    /// Convierte MotivoFinalizacionSesion a string para almacenamiento
    /// </summary>
    public static string ToStringValue(this MotivoFinalizacionSesion motivo)
    {
        return motivo switch
        {
            MotivoFinalizacionSesion.Logout => "LOGOUT",
            MotivoFinalizacionSesion.Timeout => "TIMEOUT",
            MotivoFinalizacionSesion.SecurityEvent => "SECURITY_EVENT",
            _ => throw new ArgumentOutOfRangeException(nameof(motivo), motivo, "Motivo de finalización no válido")
        };
    }

    /// <summary>
    /// Convierte TipoToken a string para almacenamiento
    /// </summary>
    public static string ToStringValue(this TipoToken tipoToken)
    {
        return tipoToken switch
        {
            TipoToken.Bearer => "Bearer",
            _ => throw new ArgumentOutOfRangeException(nameof(tipoToken), tipoToken, "Tipo de token no válido")
        };
    }
}
