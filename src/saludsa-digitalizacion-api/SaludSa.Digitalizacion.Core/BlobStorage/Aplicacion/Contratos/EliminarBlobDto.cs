namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;

/// <summary>
/// DTO para eliminar un blob
/// </summary>
public class EliminarBlobDto
{
    /// <summary>
    /// Nombre del contenedor
    /// </summary>
    public string Contenedor { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del blob a eliminar
    /// </summary>
    public string NombreBlob { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del secreto en Key Vault que contiene la cadena de conexión de Blob Storage (opcional, si es null usa la conexión por defecto).
    /// El nombre debe ser exactamente como está almacenado en Key Vault.
    /// </summary>
    public string? NombreConexion { get; set; }
}
