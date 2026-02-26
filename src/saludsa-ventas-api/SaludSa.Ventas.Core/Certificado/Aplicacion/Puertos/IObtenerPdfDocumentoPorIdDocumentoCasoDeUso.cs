using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto para obtener el PDF de un documento por su ID en binario (descarga).
/// </summary>
public interface IObtenerPdfDocumentoPorIdDocumentoCasoDeUso
{
    /// <summary>
    /// Obtiene el PDF del documento desde Ventas.Documentos (campo Repositorio) y lo retorna en binario (bytes + nombre archivo).
    /// </summary>
    /// <param name="idDocumento">ID del documento</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Contenido del PDF y nombre de archivo para descarga</returns>
    /// <exception cref="SaludSa.Ventas.Core.Certificado.Dominio.Excepciones.DocumentoNoEncontradoException">Cuando no existe el documento o no tiene Repositorio</exception>
    /// <exception cref="SaludSa.Ventas.Core.Certificado.Dominio.Excepciones.PdfNoDisponibleException">Cuando no se puede descargar el archivo desde el repositorio</exception>
    Task<PdfDocumentoBinarioRespuesta> EjecutarAsync(
        Guid idDocumento,
        CancellationToken cancellationToken = default);
}
