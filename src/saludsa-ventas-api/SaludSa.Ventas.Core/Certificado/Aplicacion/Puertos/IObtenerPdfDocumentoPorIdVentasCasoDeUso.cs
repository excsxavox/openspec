using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto para obtener el PDF de un documento asociado a una venta en Base64
/// </summary>
public interface IObtenerPdfDocumentoPorIdVentasCasoDeUso
{
    /// <summary>
    /// Obtiene el PDF del documento asociado a la venta desde Ventas.Documentos (campo Repositorio) y lo retorna en Base64
    /// </summary>
    /// <exception cref="SaludSa.Ventas.Core.Certificado.Dominio.Excepciones.DocumentoNoEncontradoExcepcion">Cuando no existe documento con Repositorio para la venta</exception>
    /// <exception cref="SaludSa.Ventas.Core.Certificado.Dominio.Excepciones.PdfNoDisponibleExcepcion">Cuando no se puede descargar el archivo desde el repositorio</exception>
    Task<PdfDocumentoBase64Respuesta> EjecutarAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default);
}
