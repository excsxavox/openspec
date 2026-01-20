namespace SaludSa.BlobStorage.Nucleo.BlobStorage.Aplicacion.Contratos;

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
}
