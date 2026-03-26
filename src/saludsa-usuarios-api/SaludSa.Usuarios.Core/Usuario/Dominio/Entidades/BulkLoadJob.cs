namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

/// <summary>
/// Entidad que representa un job de carga masiva de usuarios
/// </summary>
public class BulkLoadJob
{
    /// <summary>
    /// ID único del job (GUID)
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del archivo Excel subido
    /// </summary>
    public string NombreArchivo { get; set; } = string.Empty;

    /// <summary>
    /// Ruta del archivo en Blob Storage
    /// </summary>
    public string RutaBlob { get; set; } = string.Empty;

    /// <summary>
    /// Estado actual del job
    /// </summary>
    public EstadoBulkLoadJob Estado { get; set; }

    /// <summary>
    /// Fecha y hora de creación
    /// </summary>
    public DateTime FechaCreacion { get; set; }

    /// <summary>
    /// Fecha y hora de inicio del procesamiento
    /// </summary>
    public DateTime? FechaInicio { get; set; }

    /// <summary>
    /// Fecha y hora de finalización
    /// </summary>
    public DateTime? FechaFinalizacion { get; set; }

    /// <summary>
    /// Progreso del procesamiento (0-100)
    /// </summary>
    public int Progreso { get; set; }

    /// <summary>
    /// Mensaje de estado o error
    /// </summary>
    public string? Mensaje { get; set; }

    /// <summary>
    /// Total de filas procesadas
    /// </summary>
    public int TotalFilas { get; set; }

    /// <summary>
    /// Filas procesadas exitosamente
    /// </summary>
    public int FilasExitosas { get; set; }

    /// <summary>
    /// Filas con errores
    /// </summary>
    public int FilasConErrores { get; set; }

    /// <summary>
    /// Errores de validación serializados como JSON
    /// </summary>
    public string? ErroresJson { get; set; }

    /// <summary>
    /// ID de la compañía que realiza la carga
    /// </summary>
    public Guid IdCompania { get; set; }

    /// <summary>
    /// Usuario que inició la carga
    /// </summary>
    public string UsuarioCreacion { get; set; } = string.Empty;
}

/// <summary>
/// Estados posibles de un job de carga masiva
/// </summary>
public enum EstadoBulkLoadJob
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