namespace SaludSa.LoggingApi.Abstractions;

/// <summary>
/// Evento de auditoría para consumo de APIs externas.
/// Captura request/response, tiempos y códigos HTTP.
/// </summary>
public class ApiExternaEvento : AuditoriaEventoBase
{
    /// <summary>
    /// Nombre de la API externa consumida
    /// </summary>
    public string NombreApiExterna { get; set; } = default!;

    /// <summary>
    /// URL final del request
    /// </summary>
    public string UrlRequest { get; set; } = default!;

    /// <summary>
    /// Método HTTP utilizado (GET, POST, PUT, DELETE, etc.)
    /// </summary>
    public string MetodoHttp { get; set; } = default!;

    /// <summary>
    /// Payload del request enviado (JSON string)
    /// </summary>
    public string? PayloadRequest { get; set; }

    /// <summary>
    /// Payload del response recibido (JSON string)
    /// </summary>
    public string? PayloadResponse { get; set; }

    /// <summary>
    /// Código HTTP de respuesta
    /// </summary>
    public int ResultadoHttp { get; set; }

    /// <summary>
    /// Fecha y hora de envío del request (UTC)
    /// </summary>
    public DateTime FechaHoraRequest { get; set; }

    /// <summary>
    /// Fecha y hora de recepción del response (UTC)
    /// </summary>
    public DateTime FechaHoraResponse { get; set; }

    /// <summary>
    /// Indica si la llamada fue exitosa
    /// </summary>
    public bool Exito { get; set; }

    /// <summary>
    /// Tiempo de respuesta en milisegundos
    /// </summary>
    public long TiempoRespuestaMs => (long)(FechaHoraResponse - FechaHoraRequest).TotalMilliseconds;

    public ApiExternaEvento()
    {
        TipoEvento = "auditoria.api.externa";
    }
}

