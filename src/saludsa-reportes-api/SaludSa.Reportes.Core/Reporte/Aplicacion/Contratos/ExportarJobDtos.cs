using System.Text.Json;
using System.Text.Json.Serialization;

namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Request para crear un job de exportación asíncrono
/// </summary>
public record CrearExportJobRequest(
    /// <summary>
    /// Tipo de reporte a exportar
    /// </summary>
    [property: JsonPropertyName("tipoReporte")]
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    TipoReporte TipoReporte,

    /// <summary>
    /// Tipo de exportación (Excel, CSV, etc.)
    /// </summary>
    [property: JsonPropertyName("tipoExportacion")]
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    ExportType TipoExportacion,

    /// <summary>
    /// Nombre del reporte que se mostrará en el archivo
    /// </summary>
    [property: JsonPropertyName("nombreReporte")]
    string NombreReporte,

    /// <summary>
    /// Nombre del archivo que se generará
    /// </summary>
    [property: JsonPropertyName("nombreArchivo")]
    string NombreArchivo,

    /// <summary>
    /// Filtros de la consulta (genérico, se deserializará según el tipo de reporte)
    /// </summary>
    [property: JsonPropertyName("filtros")]
    JsonElement Filtros,

    /// <summary>
    /// ID del Sponsor para obtener el logo (opcional)
    /// </summary>
    [property: JsonPropertyName("sponsorId")]
    string? SponsorId = null,

    /// <summary>
    /// Mapeo personalizado de nombres de columnas (opcional)
    /// </summary>
    [property: JsonPropertyName("columnMappings")]
    Dictionary<string, string>? ColumnMappings = null
);

/// <summary>
/// Respuesta al crear un job de exportación
/// </summary>
public record CrearExportJobResponse(
    /// <summary>
    /// ID único del job
    /// </summary>
    [property: JsonPropertyName("jobId")]
    string JobId,

    /// <summary>
    /// Estado actual del job
    /// </summary>
    [property: JsonPropertyName("estado")]
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    EstadoExportJob Estado,

    /// <summary>
    /// Fecha y hora de creación del job
    /// </summary>
    [property: JsonPropertyName("fechaCreacion")]
    DateTime FechaCreacion,

    /// <summary>
    /// URL para consultar el estado del job
    /// </summary>
    [property: JsonPropertyName("urlEstado")]
    string UrlEstado
);

/// <summary>
/// Respuesta al consultar el estado de un job
/// </summary>
public record EstadoExportJobResponse(
    /// <summary>
    /// ID único del job
    /// </summary>
    [property: JsonPropertyName("jobId")]
    string JobId,

    /// <summary>
    /// Estado actual del job
    /// </summary>
    [property: JsonPropertyName("estado")]
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    EstadoExportJob Estado,

    /// <summary>
    /// Fecha y hora de creación del job
    /// </summary>
    [property: JsonPropertyName("fechaCreacion")]
    DateTime FechaCreacion,

    /// <summary>
    /// Fecha y hora de inicio del procesamiento (si aplica)
    /// </summary>
    [property: JsonPropertyName("fechaInicio")]
    DateTime? FechaInicio,

    /// <summary>
    /// Fecha y hora de finalización (si aplica)
    /// </summary>
    [property: JsonPropertyName("fechaFinalizacion")]
    DateTime? FechaFinalizacion,

    /// <summary>
    /// Progreso del procesamiento (0-100)
    /// </summary>
    [property: JsonPropertyName("progreso")]
    int Progreso,

    /// <summary>
    /// Mensaje de estado o error
    /// </summary>
    [property: JsonPropertyName("mensaje")]
    string? Mensaje,

    /// <summary>
    /// URL de descarga directa (SAS) cuando el job está listo
    /// </summary>
    [property: JsonPropertyName("urlDescarga")]
    string? UrlDescarga,

    /// <summary>
    /// Tamaño del archivo en bytes (cuando está listo)
    /// </summary>
    [property: JsonPropertyName("tamañoBytes")]
    long? TamañoBytes,

    /// <summary>
    /// Nombre del archivo generado
    /// </summary>
    [property: JsonPropertyName("nombreArchivo")]
    string? NombreArchivo
);

/// <summary>
/// Estados posibles de un job de exportación
/// </summary>
public enum EstadoExportJob
{
    /// <summary>
    /// Job en cola, esperando procesamiento
    /// </summary>
    EnCola,

    /// <summary>
    /// Job siendo procesado actualmente
    /// </summary>
    Procesando,

    /// <summary>
    /// Job completado exitosamente
    /// </summary>
    Completado,

    /// <summary>
    /// Job falló durante el procesamiento
    /// </summary>
    Fallido,

    /// <summary>
    /// Job cancelado
    /// </summary>
    Cancelado
}