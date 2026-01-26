namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Request para actualizar un documento existente
/// </summary>
public record ActualizarDocumentoRequest(
    Guid IdDocumentos,
    Guid IdVentas,
    string IdCatTipoDocumento,
    string? NumeroCertificado,
    string Repositorio,
    string NombreArchivo,
    string Extension,
    int Tamanio,
    string IdCatEstadoDocumento,
    Guid IdGeneradoPorUsuario,
    DateTime? FechaGeneracion,
    string? ReferenciaExterna,
    int? IdContratoAffinity = null,
    string? CodigoDigitalizacion = null);
