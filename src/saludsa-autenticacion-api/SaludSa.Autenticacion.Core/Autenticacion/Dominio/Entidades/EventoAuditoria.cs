namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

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

    /// <summary>
    /// Constructor de la entidad EventoAuditoria
    /// </summary>
    /// <param name="idUsuario">ID del usuario relacionado al evento</param>
    /// <param name="tipoEvento">Tipo de evento (ej: "LOGIN_EXITOSO", "TOKEN_REFRESCADO", "LOGOUT")</param>
    /// <param name="descripcion">Descripción detallada del evento</param>
    /// <param name="ipAddress">Dirección IP de origen</param>
    /// <param name="userAgent">User Agent del navegador (opcional)</param>
    /// <param name="datosAdicionales">Datos adicionales en formato JSON (opcional)</param>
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
