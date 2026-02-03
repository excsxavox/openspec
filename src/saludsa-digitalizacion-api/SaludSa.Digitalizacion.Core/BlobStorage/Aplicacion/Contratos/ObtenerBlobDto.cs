namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;

/// <summary>
/// DTO para obtener un blob
/// </summary>
public class ObtenerBlobDto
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
    /// Contenido del blob (bytes)
    /// </summary>
    public byte[] Contenido { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Información del blob
    /// </summary>
    public BlobDto Informacion { get; set; } = new();
}
