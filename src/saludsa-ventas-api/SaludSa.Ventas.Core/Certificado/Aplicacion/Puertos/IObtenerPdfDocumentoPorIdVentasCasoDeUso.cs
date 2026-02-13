using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto para obtener el PDF de un documento asociado a una venta en binario.
/// </summary>
public interface IObtenerPdfDocumentoPorIdVentasCasoDeUso
{
    /// <summary>
    /// Obtiene el PDF del documento asociado a la venta desde Ventas.Documentos (campo Repositorio) y lo retorna en binario (bytes + nombre archivo).
    /// </summary>
    /// <exception cref="SaludSa.Ventas.Core.Certificado.Dominio.Excepciones.DocumentoNoEncontradoException">Cuando no existe documento con Repositorio para la venta</exception>
    /// <exception cref="SaludSa.Ventas.Core.Certificado.Dominio.Excepciones.PdfNoDisponibleException">Cuando no se puede descargar el archivo desde el repositorio</exception>
    Task<PdfDocumentoBinarioRespuesta> EjecutarAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default);
}
