namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Response para actualizar un documento
/// </summary>
public record ActualizarDocumentoResponse(
    Guid IdDocumentos,
    DateTime FechaModificacion);
