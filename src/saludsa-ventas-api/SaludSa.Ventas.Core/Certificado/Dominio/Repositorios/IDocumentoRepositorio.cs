using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de Documento
/// </summary>
public interface IDocumentoRepositorio
{
    /// <summary>
    /// Consulta documentos con filtros y paginación
    /// </summary>
    Task<(List<Documento> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarDocumentosFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los documentos con filtros (sin paginación)
    /// </summary>
    Task<List<Documento>> ConsultarTodosAsync(
        ConsultarDocumentosFiltros filtros,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un documento por su ID (sin tracking, para consultas)
    /// </summary>
    Task<Documento?> ObtenerPorIdAsync(
        Guid idDocumentos,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un documento por su ID con tracking (para actualizaciones)
    /// </summary>
    Task<Documento?> ObtenerPorIdConTrackingAsync(
        Guid idDocumentos,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene documentos por ID de venta
    /// </summary>
    Task<List<Documento>> ObtenerPorIdVentasAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene documentos por múltiples IDs de venta en una sola consulta.
    /// Retorna diccionario IdVentas -> lista de documentos (ordenados por FechaCreacion desc).
    /// </summary>
    Task<IReadOnlyDictionary<Guid, List<Documento>>> ObtenerPorIdsVentasAsync(
        IReadOnlyList<Guid> idsVentas,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo documento
    /// </summary>
    Task<Documento> CrearAsync(
        Documento documento,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un documento existente
    /// </summary>
    Task<Documento> ActualizarAsync(
        Documento documento,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un documento por número de certificado con tracking (para actualizaciones)
    /// </summary>
    Task<Documento?> ObtenerPorNumeroCertificadoConTrackingAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Filtros para consultar documentos
/// </summary>
public record ConsultarDocumentosFiltros(
    Guid? IdVentas = null,
    string? IdCatTipoDocumento = null,
    string? IdCatEstadoDocumento = null,
    string? NumeroCertificado = null,
    Guid? IdGeneradoPorUsuario = null,
    DateTime? FechaGeneracionDesde = null,
    DateTime? FechaGeneracionHasta = null);
