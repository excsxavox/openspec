namespace SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Contratos;

/// <summary>
/// DTO para crear un blob
/// </summary>
public class CrearBlobDto
{
    /// <summary>
    /// Nombre del contenedor
    /// </summary>
    public string Contenedor { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del blob (ruta completa dentro del contenedor)
    /// </summary>
    public string NombreBlob { get; set; } = string.Empty;

    /// <summary>
    /// Contenido del blob (bytes)
    /// </summary>
    public byte[] Contenido { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Tipo de contenido (MIME type), opcional
    /// </summary>
    public string? TipoContenido { get; set; }

    /// <summary>
    /// Metadatos adicionales del blob, opcional
    /// </summary>
    public Dictionary<string, string>? Metadatos { get; set; }
}
