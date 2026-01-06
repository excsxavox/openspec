namespace Reportes.Aplicacion.Contratos;

public record ExportJobNotificationDto(
    string TipoEvento,
    string JobId,
    string? Estado = null,
    int? Progreso = null,
    string? Mensaje = null,
    string? UrlDescarga = null,
    string? NombreArchivo = null,
    long? TamañoBytes = null
);