using SaludSa.Digitalizacion.Core.Dominio.Entidades;

namespace SaludSa.Digitalizacion.Core.Puertos.Salida;

/// <summary>
/// Puerto de salida para operaciones de repositorio de documentos
/// </summary>
public interface IDocumentoDigitalizacionRepositorio
{
    /// <summary>
    /// Obtiene todos los documentos activos de un registro
    /// </summary>
    Task<List<DocumentoDigitalizacion>> ObtenerPorRegistroAsync(
        Guid idRegistro,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un documento por su ID
    /// </summary>
    Task<DocumentoDigitalizacion?> ObtenerPorIdAsync(
        Guid idDocumento,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene múltiples documentos por sus IDs
    /// </summary>
    Task<List<DocumentoDigitalizacion>> ObtenerPorIdsAsync(
        List<Guid> idsDocumentos,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo documento
    /// </summary>
    Task<DocumentoDigitalizacion> CrearAsync(
        DocumentoDigitalizacion documento,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea múltiples documentos
    /// </summary>
    Task<List<DocumentoDigitalizacion>> CrearVariosAsync(
        List<DocumentoDigitalizacion> documentos,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un documento
    /// </summary>
    Task ActualizarAsync(
        DocumentoDigitalizacion documento,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina múltiples documentos (marca como inactivos)
    /// </summary>
    Task EliminarVariosAsync(
        List<DocumentoDigitalizacion> documentos,
        CancellationToken cancellationToken = default);
}
