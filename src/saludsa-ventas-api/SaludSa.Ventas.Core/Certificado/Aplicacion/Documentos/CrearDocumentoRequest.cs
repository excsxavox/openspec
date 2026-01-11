namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Request para crear un nuevo documento
/// </summary>
public record CrearDocumentoRequest(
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
