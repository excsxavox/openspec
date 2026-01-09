namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Response para eliminar un documento
/// </summary>
public record EliminarDocumentoResponse(
    Guid IdDocumentos,
    DateTime FechaEliminacion);
