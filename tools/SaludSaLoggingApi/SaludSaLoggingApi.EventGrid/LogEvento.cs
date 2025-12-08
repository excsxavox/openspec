namespace SaludSa.LoggingApi.EventGrid;

/// <summary>
/// Evento de log que se publica a Event Grid
/// </summary>
public class LogEvento
{
    public string TipoEvento { get; set; } = "log.operacional";
    public string ServicioOrigen { get; set; } = default!;
    public string CorrelacionId { get; set; } = default!;
    public DateTime FechaEvento { get; set; } = DateTime.UtcNow;
    
    // Campos específicos de log
    public string Nivel { get; set; } = default!; // INFO, ERROR, WARNING, DEBUG
    public string Mensaje { get; set; } = default!;
    public string? Excepcion { get; set; }
    public string? StackTrace { get; set; }
    public Dictionary<string, string>? Propiedades { get; set; } // Metadata adicional
    public string? Usuario { get; set; }
    public string? IpCliente { get; set; }
}

