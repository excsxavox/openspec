namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Servicio para interactuar con Azure Blob Storage
/// </summary>
public interface IBlobStorageService
{
    /// <summary>
    /// Sube un archivo a Blob Storage y retorna la ruta
    /// </summary>
    Task<string> SubirArchivoAsync(
        string nombreArchivo,
        byte[] contenido,
        string? carpeta = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Genera una URL SAS (Shared Access Signature) para descarga directa
    /// </summary>
    Task<string> GenerarUrlSasAsync(
        string rutaBlob,
        int minutosExpiracion = 30,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina un archivo de Blob Storage
    /// </summary>
    Task EliminarArchivoAsync(
        string rutaBlob,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si un archivo existe en Blob Storage
    /// </summary>
    Task<bool> ExisteArchivoAsync(
        string rutaBlob,
        CancellationToken cancellationToken = default);
}