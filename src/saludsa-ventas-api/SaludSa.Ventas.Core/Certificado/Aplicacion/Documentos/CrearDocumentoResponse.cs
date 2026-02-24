namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Response para crear un documento
/// </summary>
public record CrearDocumentoResponse(
    DocumentoDto Documento,
    /// <summary>
    /// Nombre de archivo obtenido del servicio de digitalización (gRPC getFileName) cuando la venta tiene IdContratoAffinity.
    /// </summary>
    string? NombreArchivoDigitalizacion = null);
