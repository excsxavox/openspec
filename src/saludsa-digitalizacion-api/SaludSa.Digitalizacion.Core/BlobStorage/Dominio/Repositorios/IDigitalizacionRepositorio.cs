namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestionar blobs en Azure Blob Storage
/// </summary>
public interface IBlobStorageRepositorio
{
    /// <summary>
    /// Crea un blob en el contenedor especificado
    /// </summary>
    Task<string> CrearAsync(
        string contenedor,
        string nombreBlob,
        byte[] contenido,
        string? tipoContenido = null,
        Dictionary<string, string>? metadatos = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina un blob del contenedor especificado
    /// </summary>
    Task<bool> EliminarAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reemplaza el contenido de un blob existente
    /// </summary>
    Task<string> ReemplazarAsync(
        string contenedor,
        string nombreBlob,
        byte[] contenido,
        string? tipoContenido = null,
        Dictionary<string, string>? metadatos = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el contenido de un blob
    /// </summary>
    Task<byte[]?> ObtenerContenidoAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene información de un blob (metadatos, tamaño, etc.)
    /// </summary>
    Task<SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios.BlobInfo?> ObtenerInformacionAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si un blob existe
    /// </summary>
    Task<bool> ExisteAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Copia el contenido y metadatos del blob de origen al de destino en el mismo contenedor y elimina el origen.
    /// </summary>
    /// <param name="contenedor">Contenedor del blob.</param>
    /// <param name="nombreBlobOrigen">Ruta del blob origen.</param>
    /// <param name="nombreBlobDestino">Ruta del blob destino (no debe existir).</param>
    /// <param name="nombreConexion">Opcional, secreto Key Vault.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>URI del blob en destino.</returns>
    Task<string> MoverEnMismoContenedorAsync(
        string contenedor,
        string nombreBlobOrigen,
        string nombreBlobDestino,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Información de un blob
/// </summary>
public class BlobInfo
{
    public string Uri { get; set; } = string.Empty;
    public string TipoContenido { get; set; } = string.Empty;
    public long Tamanio { get; set; }
    public DateTimeOffset FechaModificacion { get; set; }
    public Dictionary<string, string> Metadatos { get; set; } = new();
}
