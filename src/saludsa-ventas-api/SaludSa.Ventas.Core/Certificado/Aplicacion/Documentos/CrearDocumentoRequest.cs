namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// Request para crear un nuevo documento
/// </summary>
public record CrearDocumentoRequest(
    Guid IdVentas,
    string IdCatTipoDocumento,
    string? NumeroCertificado,
    string? Repositorio, // Opcional: si se proporciona ContenidoArchivo, se subirá a blob storage y se generará la URL
    string NombreArchivo,
    string Extension,
    int Tamanio,
    string IdCatEstadoDocumento,
    Guid IdGeneradoPorUsuario,
    DateTime? FechaGeneracion,
    string? ReferenciaExterna,
    int? IdContratoAffinity = null,
    string? CodigoDigitalizacion = null,
    byte[]? ContenidoArchivo = null); // Opcional: contenido del archivo para subir a blob storage
