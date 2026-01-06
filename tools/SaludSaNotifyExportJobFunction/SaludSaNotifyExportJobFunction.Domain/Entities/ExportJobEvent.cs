namespace SaludSa.NotifyExportJobFunction.Domain.Entities;

/// <summary>
/// Evento de export job recibido desde Service Bus Topic
/// </summary>
public class ExportJobEvent
{
    public string TipoEvento { get; set; } = string.Empty; // "Progreso", "Completado", "Fallido"
    public string JobId { get; set; } = string.Empty;
    public string? Estado { get; set; }
    public int? Progreso { get; set; }
    public string? Mensaje { get; set; }
    public string? UrlDescarga { get; set; }
    public string? NombreArchivo { get; set; }
    public long? TamañoBytes { get; set; }
    public DateTime Timestamp { get; set; }
    
    // Propiedades adicionales para soportar múltiples tipos de jobs
    /// <summary>
    /// Tipo de job: "Export" (exportación de reportes) o "BulkLoad" (carga masiva)
    /// </summary>
    public string? JobType { get; set; }
    
    /// <summary>
    /// API origen: "Reportes" o "Usuarios"
    /// </summary>
    public string? ApiSource { get; set; }
}