namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Response para consulta de documentos
/// </summary>
public record ConsultarDocumentosResponse(
    List<DocumentoDto> Documentos);
