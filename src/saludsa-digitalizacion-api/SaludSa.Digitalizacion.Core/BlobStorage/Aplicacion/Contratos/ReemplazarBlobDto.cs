namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;

/// <summary>
/// DTO para reemplazar un blob existente
/// </summary>
public class ReemplazarBlobDto
{
    /// <summary>
    /// Nombre del contenedor
    /// </summary>
    public string Contenedor { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del blob a reemplazar
    /// </summary>
    public string NombreBlob { get; set; } = string.Empty;

    /// <summary>
    /// Nuevo contenido del blob (bytes)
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

    /// <summary>
    /// Nombre del secreto en Key Vault que contiene la cadena de conexión de Blob Storage (opcional, si es null usa la conexión por defecto).
    /// El nombre debe ser exactamente como está almacenado en Key Vault.
    /// </summary>
    public string? NombreConexion { get; set; }
}
