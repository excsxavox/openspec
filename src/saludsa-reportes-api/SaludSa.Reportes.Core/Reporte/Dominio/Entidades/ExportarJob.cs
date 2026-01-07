using Reportes.Aplicacion.Contratos;

namespace Reportes.Dominio.Entidades;

/// <summary>
/// Entidad que representa un job de exportación asíncrono
/// </summary>
public class ExportJob
{
    /// <summary>
    /// ID único del job (GUID)
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Tipo de reporte a exportar
    /// </summary>
    public TipoReporte TipoReporte { get; set; }

    /// <summary>
    /// Tipo de exportación (Excel, CSV, etc.)
    /// </summary>
    public ExportType TipoExportacion { get; set; }

    /// <summary>
    /// Nombre del reporte
    /// </summary>
    public string NombreReporte { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del archivo a generar
    /// </summary>
    public string NombreArchivo { get; set; } = string.Empty;

    /// <summary>
    /// Filtros serializados como JSON
    /// </summary>
    public string FiltrosJson { get; set; } = string.Empty;

    /// <summary>
    /// ID del Sponsor (opcional)
    /// </summary>
    public string? SponsorId { get; set; }

    /// <summary>
    /// Mapeo de columnas serializado como JSON (opcional)
    /// </summary>
    public string? ColumnMappingsJson { get; set; }

    /// <summary>
    /// Estado actual del job
    /// </summary>
    public EstadoExportJob Estado { get; set; }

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
    /// URL de descarga directa (SAS) cuando está listo
    /// </summary>
    public string? UrlDescarga { get; set; }

    /// <summary>
    /// Tamaño del archivo en bytes
    /// </summary>
    public long? TamañoBytes { get; set; }

    /// <summary>
    /// Nombre del archivo generado en Blob Storage
    /// </summary>
    public string? NombreArchivoGenerado { get; set; }

    /// <summary>
    /// Ruta del archivo en Blob Storage
    /// </summary>
    public string? RutaBlob { get; set; }
}