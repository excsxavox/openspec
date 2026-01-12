namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Request para actualizar un documento existente
/// </summary>
public record ActualizarDocumentoRequest(
    Guid IdDocumentos,
    Guid IdVentas,
    Guid IdCatTipoDocumento,
    string NumeroCertificado,
    string Repositorio,
    string NombreArchivo,
    string Extension,
    int Tamanio,
    Guid IdCatEstadoDocumento,
    Guid IdGeneradoPorUsuario,
    DateTime? FechaGeneracion,
    string? ReferenciaExterna);
