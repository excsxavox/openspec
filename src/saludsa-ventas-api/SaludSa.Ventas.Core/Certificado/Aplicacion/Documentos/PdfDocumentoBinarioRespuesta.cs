namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Contrato de respuesta para el PDF del documento en binario (bytes + nombre archivo).
/// </summary>
public record PdfDocumentoBinarioRespuesta(
    byte[] Contenido,
    string NombreArchivo);
