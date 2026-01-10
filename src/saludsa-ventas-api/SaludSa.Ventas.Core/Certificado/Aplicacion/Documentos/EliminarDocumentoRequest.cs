namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Request para eliminar (soft delete) un documento
/// </summary>
public record EliminarDocumentoRequest(
    Guid IdDocumentos);
