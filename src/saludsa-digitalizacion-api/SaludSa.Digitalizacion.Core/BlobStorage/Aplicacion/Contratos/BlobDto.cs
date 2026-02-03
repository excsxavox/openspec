namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;

/// <summary>
/// DTO que representa un blob
/// </summary>
public class BlobDto
{
    /// <summary>
    /// Nombre del contenedor
    /// </summary>
    public string Contenedor { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del blob
    /// </summary>
    public string NombreBlob { get; set; } = string.Empty;

    /// <summary>
    /// URI del blob
    /// </summary>
    public string Uri { get; set; } = string.Empty;

    /// <summary>
    /// Tipo de contenido
    /// </summary>
    public string TipoContenido { get; set; } = string.Empty;

    /// <summary>
    /// Tamaño del blob en bytes
    /// </summary>
    public long Tamanio { get; set; }

    /// <summary>
    /// Fecha de última modificación
    /// </summary>
    public DateTimeOffset FechaModificacion { get; set; }

    /// <summary>
    /// Metadatos del blob
    /// </summary>
    public Dictionary<string, string> Metadatos { get; set; } = new();
}
