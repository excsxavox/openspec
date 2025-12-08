namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Entidades;

/// <summary>
/// Entidad que representa un intento de autenticación fallido
/// </summary>
public class IntentoIncorrecto
{
    /// <summary>
    /// Identificador único del intento
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// ID del usuario que intentó autenticarse
    /// </summary>
    public Guid IdUsuario { get; private set; }

    /// <summary>
    /// Correo del usuario (puede ser incorrecto)
    /// </summary>
    public string Correo { get; private set; }

    /// <summary>
    /// Dirección IP desde la que se realizó el intento
    /// </summary>
    public string IpAddress { get; private set; }

    /// <summary>
    /// User Agent del navegador
    /// </summary>
    public string? UserAgent { get; private set; }

    /// <summary>
    /// Motivo o razón del fallo
    /// </summary>
    public string MotivoFallo { get; private set; }

    /// <summary>
    /// Fecha y hora del intento (UTC)
    /// </summary>
    public DateTime Timestamp { get; private set; }

    private IntentoIncorrecto()
    {
        Correo = string.Empty;
        IpAddress = string.Empty;
        MotivoFallo = string.Empty;
    }

    public IntentoIncorrecto(
        Guid idUsuario,
        string correo,
        string ipAddress,
        string motivoFallo,
        string? userAgent = null)
    {
        Id = Guid.NewGuid();
        IdUsuario = idUsuario;
        Correo = correo ?? string.Empty;
        IpAddress = ipAddress ?? "desconocida";
        UserAgent = userAgent;
        MotivoFallo = motivoFallo ?? "No especificado";
        Timestamp = DateTime.UtcNow;
    }
}
