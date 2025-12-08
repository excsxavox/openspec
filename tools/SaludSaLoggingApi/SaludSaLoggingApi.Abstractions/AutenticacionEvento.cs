namespace SaludSa.LoggingApi.Abstractions;

/// <summary>
/// Evento de auditoría para eventos de autenticación.
/// Captura login, logout, intentos fallidos, elevación de privilegios.
/// </summary>
public class AutenticacionEvento : AuditoriaEventoBase
{
    /// <summary>
    /// Proveedor de identidad utilizado (EntraID, Entra External ID, etc.)
    /// </summary>
    public string ProveedorIdentidad { get; set; } = default!;

    /// <summary>
    /// Resultado de la autenticación: SUCCESS, FAILED
    /// </summary>
    public string ResultadoAutenticacion { get; set; } = default!;

    /// <summary>
    /// Motivo del fallo (opcional, solo si falló)
    /// </summary>
    public string? MotivoFallo { get; set; }

    /// <summary>
    /// Información del dispositivo origen (navegador, OS)
    /// </summary>
    public string? Dispositivo { get; set; }

    /// <summary>
    /// Acción de autenticación realizada
    /// </summary>
    public string Accion { get; set; } = default!;

    public AutenticacionEvento()
    {
        TipoEvento = "auditoria.autenticacion";
    }

    /// <summary>
    /// Crea un evento de login exitoso
    /// </summary>
    public static AutenticacionEvento LoginExitoso(string usuario, string proveedorIdentidad, string? dispositivo = null)
    {
        return new AutenticacionEvento
        {
            Usuario = usuario,
            ProveedorIdentidad = proveedorIdentidad,
            ResultadoAutenticacion = "SUCCESS",
            Accion = "LOGIN",
            Dispositivo = dispositivo,
            FechaEvento = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Crea un evento de login fallido
    /// </summary>
    public static AutenticacionEvento LoginFallido(string? usuario, string proveedorIdentidad, string motivoFallo, string? dispositivo = null)
    {
        return new AutenticacionEvento
        {
            Usuario = usuario,
            ProveedorIdentidad = proveedorIdentidad,
            ResultadoAutenticacion = "FAILED",
            Accion = "LOGIN",
            MotivoFallo = motivoFallo,
            Dispositivo = dispositivo,
            FechaEvento = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Crea un evento de logout
    /// </summary>
    public static AutenticacionEvento Logout(string usuario, string proveedorIdentidad)
    {
        return new AutenticacionEvento
        {
            Usuario = usuario,
            ProveedorIdentidad = proveedorIdentidad,
            ResultadoAutenticacion = "SUCCESS",
            Accion = "LOGOUT",
            FechaEvento = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Crea un evento de refresco de token
    /// </summary>
    public static AutenticacionEvento TokenRefrescado(string usuario, string proveedorIdentidad)
    {
        return new AutenticacionEvento
        {
            Usuario = usuario,
            ProveedorIdentidad = proveedorIdentidad,
            ResultadoAutenticacion = "SUCCESS",
            Accion = "TOKEN_REFRESH",
            FechaEvento = DateTime.UtcNow
        };
    }
}

