namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Interface del cliente gRPC para consumir el servicio de Digitalización (anteriormente Blob Storage)
/// </summary>
public interface IBlobStorageGrpcClient
{
    /// <summary>
    /// Crea un nuevo blob en el contenedor especificado
    /// </summary>
    /// <param name="contenedor">Nombre del contenedor</param>
    /// <param name="nombreBlob">Nombre del blob (ruta completa)</param>
    /// <param name="contenido">Contenido del archivo en bytes</param>
    /// <param name="tipoContenido">Tipo MIME del contenido (opcional)</param>
    /// <param name="metadatos">Metadatos adicionales (opcional)</param>
    /// <param name="nombreConexion">Nombre del secreto en Key Vault para la cadena de conexión (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>URI del blob creado</returns>
    Task<string> CrearBlobAsync(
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
    /// <param name="contenedor">Nombre del contenedor</param>
    /// <param name="nombreBlob">Nombre del blob (ruta completa)</param>
    /// <param name="nombreConexion">Nombre del secreto en Key Vault para la cadena de conexión (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si se eliminó exitosamente, false en caso contrario</returns>
    Task<bool> EliminarBlobAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el contenido de un blob
    /// </summary>
    /// <param name="contenedor">Nombre del contenedor</param>
    /// <param name="nombreBlob">Nombre del blob (ruta completa)</param>
    /// <param name="nombreConexion">Nombre del secreto en Key Vault para la cadena de conexión (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Contenido del blob en bytes, o null si no existe</returns>
    Task<byte[]?> ObtenerBlobAsync(
        string contenedor,
        string nombreBlob,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea bajo una carpeta raíz las subcarpetas virtuales ACTUALIZADOS, DESTINO y ELIMINADOS (idempotente).
    /// </summary>
    /// <param name="nombreCarpetaRaiz">Nombre de la carpeta principal (el servidor sanitiza).</param>
    /// <param name="contenedor">Opcional; vacío usa el contenedor por defecto del servicio.</param>
    /// <param name="nombreConexion">Opcional, secreto Key Vault.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task<CrearEstructuraCarpetasDigitalizacionResultadoGrpc> CrearEstructuraCarpetasDigitalizacionAsync(
        string nombreCarpetaRaiz,
        string? contenedor = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Mueve un archivo entre subcarpetas ACTUALIZADOS, DESTINO y ELIMINADOS bajo la misma raíz de sponsor.
    /// </summary>
    /// <param name="nombreCarpetaRaiz">Carpeta raíz del sponsor (el servidor sanitiza).</param>
    /// <param name="carpetaOrigen">Nombre de la carpeta origen (p. ej. DESTINO).</param>
    /// <param name="carpetaDestino">Nombre de la carpeta destino (p. ej. ELIMINADOS).</param>
    /// <param name="rutaRelativaBlob">Ruta del archivo relativa a la carpeta origen.</param>
    /// <param name="contenedor">Opcional; vacío usa el contenedor por defecto del servicio.</param>
    /// <param name="nombreConexion">Opcional, secreto Key Vault.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    Task<MoverBlobDigitalizacionResultadoGrpc> MoverBlobDigitalizacionAsync(
        string nombreCarpetaRaiz,
        string carpetaOrigen,
        string carpetaDestino,
        string rutaRelativaBlob,
        string? contenedor = null,
        string? nombreConexion = null,
        CancellationToken cancellationToken = default);
}
