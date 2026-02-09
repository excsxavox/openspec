namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Contrato de respuesta para el PDF del documento en Base64
/// </summary>
public record PdfDocumentoBase64Respuesta(
    string ContenidoBase64,
    string NombreArchivo);
