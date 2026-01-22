namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para procesar y descargar imágenes.
/// Abstrae la lógica de infraestructura (HTTP, Blob Storage) del dominio.
/// </summary>
public interface IServicioImagenes
{
    /// <summary>
    /// Obtiene la URL base del CDN para las imágenes de certificados
    /// </summary>
    string ObtenerUrlBaseCdn();

    /// <summary>
    /// Obtiene la URL de la imagen de marca de agua para certificados
    /// </summary>
    string ObtenerUrlMarcaAgua();

    /// <summary>
    /// Descarga una imagen desde una URL y la convierte a Base64
    /// </summary>
    /// <param name="urlImagen">URL de la imagen a descargar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Data URI en formato Base64 o string vacío si falla</returns>
    Task<string> DescargarImagenComoBase64Async(string urlImagen, CancellationToken cancellationToken = default);

    /// <summary>
    /// Procesa el HTML reemplazando referencias a imágenes con URLs completas o Base64
    /// </summary>
    /// <param name="html">HTML a procesar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>HTML con las imágenes procesadas</returns>
    Task<string> ProcesarImagenesEnHtmlAsync(string html, CancellationToken cancellationToken = default);
}

