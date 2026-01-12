namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Response para crear un documento
/// </summary>
public record CrearDocumentoResponse(
    Guid IdDocumentos,
    Guid IdVentas,
    DateTime FechaCreacion);
