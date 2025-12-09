namespace SaludSa.Compartido.Logging.Abstractions;

/// <summary>
/// Evento de auditoría para consumo de APIs externas.
/// Captura request/response, tiempos y códigos HTTP.
/// </summary>
public class ApiExternaEvento : AuditoriaEventoBase
{
    public string NombreApiExterna { get; set; } = default!;
    public string UrlRequest { get; set; } = default!;
    public string MetodoHttp { get; set; } = default!;
    public string? PayloadRequest { get; set; }
    public string? PayloadResponse { get; set; }
    public int ResultadoHttp { get; set; }
    public DateTime FechaHoraRequest { get; set; }
    public DateTime FechaHoraResponse { get; set; }
    public bool Exito { get; set; }
    public long TiempoRespuestaMs => (long)(FechaHoraResponse - FechaHoraRequest).TotalMilliseconds;

    public ApiExternaEvento()
    {
        TipoEvento = "auditoria.api.externa";
    }
}

