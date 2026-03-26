namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Request para obtener un documento por ID
/// </summary>
public record ObtenerDocumentoRequest(
    Guid IdDocumentos);
