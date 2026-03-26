namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;

/// <summary>
/// DTO de documento para respuestas
/// </summary>
public record DocumentoDto(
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
    int? IdContratoAffinity,
    string? CodigoDigitalizacion,
    bool Activo,
    DateTime? FechaCreacion,
    DateTime? FechaModificacion,
    DateTime? FechaEliminacion,
    string UsuarioCreacion,
    string? UsuarioModificacion,
    string? UsuarioEliminacion);
