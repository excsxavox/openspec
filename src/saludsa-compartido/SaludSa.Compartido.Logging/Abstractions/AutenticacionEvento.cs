namespace SaludSa.Compartido.Logging.Abstractions;

/// <summary>
/// Evento de auditoría para eventos de autenticación.
/// </summary>
public class AutenticacionEvento : AuditoriaEventoBase
{
    public string ProveedorIdentidad { get; set; } = default!;
    public string ResultadoAutenticacion { get; set; } = default!;
    public string? MotivoFallo { get; set; }
    public string? Dispositivo { get; set; }
    public string Accion { get; set; } = default!;

    public AutenticacionEvento()
    {
        TipoEvento = "auditoria.autenticacion";
    }

    public static AutenticacionEvento LoginExitoso(string usuario, string proveedorIdentidad, string? dispositivo = null) =>
        new() { Usuario = usuario, ProveedorIdentidad = proveedorIdentidad, ResultadoAutenticacion = "SUCCESS", Accion = "LOGIN", Dispositivo = dispositivo };

    public static AutenticacionEvento LoginFallido(string? usuario, string proveedorIdentidad, string motivoFallo, string? dispositivo = null) =>
        new() { Usuario = usuario, ProveedorIdentidad = proveedorIdentidad, ResultadoAutenticacion = "FAILED", Accion = "LOGIN", MotivoFallo = motivoFallo, Dispositivo = dispositivo };

    public static AutenticacionEvento Logout(string usuario, string proveedorIdentidad) =>
        new() { Usuario = usuario, ProveedorIdentidad = proveedorIdentidad, ResultadoAutenticacion = "SUCCESS", Accion = "LOGOUT" };

    public static AutenticacionEvento TokenRefrescado(string usuario, string proveedorIdentidad) =>
        new() { Usuario = usuario, ProveedorIdentidad = proveedorIdentidad, ResultadoAutenticacion = "SUCCESS", Accion = "TOKEN_REFRESH" };
}

