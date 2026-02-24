using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;

/// <summary>
/// Caso de uso para obtener el PDF de un documento por su ID desde Ventas.Documentos (Repositorio) y devolverlo en binario.
/// </summary>
public class ObtenerPdfDocumentoPorIdDocumentoCasoDeUso : IObtenerPdfDocumentoPorIdDocumentoCasoDeUso
{
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IServicioBlobStorage _servicioBlobStorage;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el caso de uso con repositorio, servicio de blob storage y logger.
    /// </summary>
    public ObtenerPdfDocumentoPorIdDocumentoCasoDeUso(
        IDocumentoRepositorio documentoRepositorio,
        IServicioBlobStorage servicioBlobStorage,
        ILoggerPort loggerEventGrid)
    {
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        _servicioBlobStorage = servicioBlobStorage ?? throw new ArgumentNullException(nameof(servicioBlobStorage));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<PdfDocumentoBinarioRespuesta> EjecutarAsync(
        Guid idDocumento,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var documento = await _documentoRepositorio.ObtenerPorIdAsync(idDocumento, cancellationToken);

            if (documento == null || string.IsNullOrWhiteSpace(documento.Repositorio))
            {
                throw new DocumentoNoEncontradoException(idDocumento, porIdDocumento: true);
            }

            var pdfBytes = await _servicioBlobStorage.DescargarCertificadoPdfAsync(
                documento.Repositorio,
                cancellationToken);

            if (pdfBytes == null || pdfBytes.Length == 0)
            {
                throw new PdfNoDisponibleException();
            }

            var nombreArchivo = string.IsNullOrWhiteSpace(documento.NombreArchivo)
                ? "documento.pdf"
                : documento.NombreArchivo;

            return new PdfDocumentoBinarioRespuesta(Contenido: pdfBytes, NombreArchivo: nombreArchivo);
        }
        catch (DocumentoNoEncontradoException)
        {
            throw;
        }
        catch (PdfNoDisponibleException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al obtener PDF del documento por ID", ex);
            throw new PdfNoDisponibleException();
        }
    }
}
