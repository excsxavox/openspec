using System.Text.Json;
using System.Text.Json.Serialization;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

/// <summary>
/// Request para crear un job de carga masiva
/// </summary>
public record CrearBulkLoadJobRequest(
    /// <summary>
    /// Nombre del archivo Excel
    /// </summary>
    [property: JsonPropertyName("nombreArchivo")]
    string NombreArchivo,

    /// <summary>
    /// Ruta del archivo en Blob Storage
    /// </summary>
    [property: JsonPropertyName("rutaBlob")]
    string RutaBlob
);

/// <summary>
/// Respuesta al crear un job de carga masiva
/// </summary>
public record CrearBulkLoadJobResponse(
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
    EstadoBulkLoadJob Estado,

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
public record EstadoBulkLoadJobResponse(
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
    EstadoBulkLoadJob Estado,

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
    /// Total de filas procesadas
    /// </summary>
    [property: JsonPropertyName("totalFilas")]
    int TotalFilas,

    /// <summary>
    /// Filas procesadas exitosamente
    /// </summary>
    [property: JsonPropertyName("filasExitosas")]
    int FilasExitosas,

    /// <summary>
    /// Filas con errores
    /// </summary>
    [property: JsonPropertyName("filasConErrores")]
    int FilasConErrores,

    /// <summary>
    /// Errores de validación (si hay)
    /// </summary>
    [property: JsonPropertyName("errores")]
    List<ErrorValidacionDto>? Errores
);

/// <summary>
/// DTO para errores de validación
/// </summary>
public record ErrorValidacionDto(
    [property: JsonPropertyName("fila")]
    int Fila,

    [property: JsonPropertyName("campo")]
    string Campo,

    [property: JsonPropertyName("mensaje")]
    string Mensaje
);

/// <summary>
/// DTO para notificaciones de carga masiva (similar a ExportJobNotificationDto)
/// </summary>
public record BulkLoadJobNotificationDto(
    string TipoEvento,
    string JobId,
    string? Estado = null,
    int? Progreso = null,
    string? Mensaje = null,
    int? TotalFilas = null,
    int? FilasExitosas = null,
    int? FilasConErrores = null,
    List<ErrorValidacionDto>? Errores = null
);

/// <summary>
/// DTO para representar un paso del proceso con su porcentaje
/// </summary>
public record ProgresoPasoDto(
    /// <summary>
    /// Porcentaje de progreso (0-100)
    /// </summary>
    [property: JsonPropertyName("porcentaje")]
    int Porcentaje,

    /// <summary>
    /// Descripción del proceso o paso
    /// </summary>
    [property: JsonPropertyName("proceso")]
    string Proceso,

    /// <summary>
    /// Timestamp del paso
    /// </summary>
    [property: JsonPropertyName("timestamp")]
    DateTime Timestamp
);

/// <summary>
/// DTO para notificar el progreso de un job de carga masiva
/// </summary>
public record BulkLoadProgresoDto(
    /// <summary>
    /// Estado actual del job
    /// </summary>
    [property: JsonPropertyName("estado")]
    string Estado,

    /// <summary>
    /// Progreso del procesamiento (0-100)
    /// </summary>
    [property: JsonPropertyName("progreso")]
    int Progreso,

    /// <summary>
    /// Total de filas procesadas
    /// </summary>
    [property: JsonPropertyName("totalFilas")]
    int TotalFilas,

    /// <summary>
    /// Filas procesadas exitosamente
    /// </summary>
    [property: JsonPropertyName("filasExitosas")]
    int FilasExitosas,

    /// <summary>
    /// Filas con errores
    /// </summary>
    [property: JsonPropertyName("filasConErrores")]
    int FilasConErrores,

    /// <summary>
    /// Mensaje de estado o información adicional
    /// </summary>
    [property: JsonPropertyName("mensaje")]
    string? Mensaje = null
);

/// <summary>
/// DTO para los parámetros de publicación de evento de progreso
/// </summary>
public record PublicarEventoProgresoRequest(
    string JobId,
    string Estado,
    int Progreso,
    int TotalFilas,
    int FilasExitosas,
    int FilasConErrores,
    string? Mensaje = null,
    List<ProgresoPasoDto>? PasosProgreso = null
);