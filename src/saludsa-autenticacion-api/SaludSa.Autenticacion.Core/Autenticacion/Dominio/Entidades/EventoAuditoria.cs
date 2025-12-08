namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Entidades;

/// <summary>
/// Entidad para auditoría de eventos de autenticación
/// </summary>
public class EventoAuditoria
{
    /// <summary>
    /// Identificador único del evento
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// ID del usuario relacionado al evento
    /// </summary>
    public Guid IdUsuario { get; private set; }

    /// <summary>
    /// Tipo de evento (ej: "LOGIN_EXITOSO", "TOKEN_REFRESCADO", "LOGOUT")
    /// </summary>
    public string TipoEvento { get; private set; }

    /// <summary>
    /// Descripción detallada del evento
    /// </summary>
    public string Descripcion { get; private set; }

    /// <summary>
    /// Dirección IP de origen
    /// </summary>
    public string IpAddress { get; private set; }

    /// <summary>
    /// User Agent del navegador
    /// </summary>
    public string? UserAgent { get; private set; }

    /// <summary>
    /// Datos adicionales en formato JSON
    /// </summary>
    public string? DatosAdicionales { get; private set; }

    /// <summary>
    /// Fecha y hora del evento (UTC)
    /// </summary>
    public DateTime Timestamp { get; private set; }

    private EventoAuditoria()
    {
        TipoEvento = string.Empty;
        Descripcion = string.Empty;
        IpAddress = string.Empty;
    }

    public EventoAuditoria(
        Guid idUsuario,
        string tipoEvento,
        string descripcion,
        string ipAddress,
        string? userAgent = null,
        string? datosAdicionales = null)
    {
        Id = Guid.NewGuid();
        IdUsuario = idUsuario;
        TipoEvento = tipoEvento;
        Descripcion = descripcion;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        DatosAdicionales = datosAdicionales;
        Timestamp = DateTime.UtcNow;
    }
}
