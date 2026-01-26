namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Request para crear un nuevo documento
/// </summary>
public record CrearDocumentoRequest(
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
