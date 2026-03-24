namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para operaciones con Azure Blob Storage
/// </summary>
public interface IServicioBlobStorage
{
    /// <summary>
    /// Sube un archivo PDF al blob storage y retorna la URL completa
    /// </summary>
    /// <param name="pdfBytes">Contenido del PDF en bytes</param>
    /// <param name="nombreArchivo">Nombre del archivo (sin extensión)</param>
    /// <param name="idVentas">Requerido: identifica la venta para resolver <c>{carpeta digitalización}/DESTINO</c> en Blob.</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>URL completa del blob donde se guardó el archivo</returns>
    Task<string> SubirCertificadoPdfAsync(
        byte[] pdfBytes,
        string nombreArchivo,
        Guid? idVentas = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si un certificado existe en el blob storage bajo la ruta de digitalización.
    /// </summary>
    /// <param name="nombreArchivo">Nombre del archivo</param>
    /// <param name="idVentas">Si no se indica, el método no puede resolver la carpeta y devuelve false.</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si existe, false en caso contrario</returns>
    Task<bool> ExisteCertificadoAsync(
        string nombreArchivo,
        Guid? idVentas = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Descarga un certificado PDF desde el blob storage usando la URL completa
    /// </summary>
    /// <param name="urlRepositorio">URL completa del blob</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Contenido del PDF en bytes, o null si no existe</returns>
    Task<byte[]?> DescargarCertificadoPdfAsync(
        string urlRepositorio,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Si la URL corresponde a un blob bajo ACTUALIZADOS o DESTINO de la estructura de digitalización,
    /// lo mueve a ELIMINADOS (mismo contenedor). Si la URL es vacía, no es digitalización o ya está en ELIMINADOS, no hace nada.
    /// </summary>
    /// <param name="urlCompletaBlob">URL absoluta guardada en <c>Documento.Repositorio</c>.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <exception cref="InvalidOperationException">Cuando el almacenamiento rechaza el movimiento (p. ej. blob destino ya existe).</exception>
    Task MoverCertificadoDeDestinoAEliminadosSiCorrespondeAsync(
        string? urlCompletaBlob,
        CancellationToken cancellationToken = default);
}
