namespace SaludSa.LoggingFunction.Application.Contratos;

/// <summary>
/// Entrada del caso de uso de procesamiento de eventos de Event Grid.
/// El adaptador (Function) traduce el evento de infraestructura a este contrato para mantener hexagonal.
/// </summary>
public class ProcesarEventoLogEntrada
{
    /// <summary>Tipo de evento (ej. log.operacional, auditoria.reporte).</summary>
    public string EventType { get; set; } = default!;

    /// <summary>Payload del evento en JSON (contenido de EventGridEvent.Data).</summary>
    public string? DataJson { get; set; }

    /// <summary>Identificador del evento en Event Grid.</summary>
    public string EventId { get; set; } = default!;

    /// <summary>Fecha/hora UTC del evento.</summary>
    public DateTime EventTimeUtc { get; set; }
}
