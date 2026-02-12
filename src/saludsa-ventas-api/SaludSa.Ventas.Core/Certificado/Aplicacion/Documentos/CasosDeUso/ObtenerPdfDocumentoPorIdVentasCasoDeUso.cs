using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el PDF de un documento asociado a una venta desde Ventas.Documentos (Repositorio) y devolverlo en binario.
/// </summary>
public class ObtenerPdfDocumentoPorIdVentasCasoDeUso : IObtenerPdfDocumentoPorIdVentasCasoDeUso
{
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IServicioBlobStorage _servicioBlobStorage;

    public ObtenerPdfDocumentoPorIdVentasCasoDeUso(
        IDocumentoRepositorio documentoRepositorio,
        IServicioBlobStorage servicioBlobStorage)
    {
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        _servicioBlobStorage = servicioBlobStorage ?? throw new ArgumentNullException(nameof(servicioBlobStorage));
    }

    /// <inheritdoc />
    public async Task<PdfDocumentoBinarioRespuesta> EjecutarAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        // ObtenerPorIdVentasAsync ya filtra por Activo y ordena por FechaCreacion DESC
        var documentos = await _documentoRepositorio.ObtenerPorIdVentasAsync(idVentas, cancellationToken);

        // Tomar el documento activo con Repositorio que sea el último subido (por FechaGeneracion)
        var documentoConRepositorio = documentos
            .Where(d => d.Activo && !string.IsNullOrWhiteSpace(d.Repositorio))
            .OrderByDescending(d => d.FechaGeneracion ?? DateTime.MinValue)
            .FirstOrDefault();

        if (documentoConRepositorio == null)
        {
            throw new DocumentoNoEncontradoException(idVentas);
        }

        var pdfBytes = await _servicioBlobStorage.DescargarCertificadoPdfAsync(
            documentoConRepositorio.Repositorio,
            cancellationToken);

        if (pdfBytes == null || pdfBytes.Length == 0)
        {
            throw new PdfNoDisponibleException();
        }

        var nombreArchivo = string.IsNullOrWhiteSpace(documentoConRepositorio.NombreArchivo)
            ? "documento.pdf"
            : documentoConRepositorio.NombreArchivo;

        return new PdfDocumentoBinarioRespuesta(Contenido: pdfBytes, NombreArchivo: nombreArchivo);
    }
}
