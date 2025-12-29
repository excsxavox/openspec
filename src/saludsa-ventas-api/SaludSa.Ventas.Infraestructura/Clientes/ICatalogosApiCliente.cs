namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Interface para cliente HTTP que consume el API de Catálogos Maestros/Detalles
/// </summary>
public interface ICatalogosApiCliente
{
    /// <summary>
    /// Obtiene un catálogo completo (maestro + detalles) por código
    /// </summary>
    Task<CatalogoCompletoResponse?> ObtenerCatalogoCompletoAsync(
        string codigo, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los catálogos maestros de una empresa
    /// </summary>
    Task<List<CatalogoMaestroResponse>?> ObtenerCatalogosMaestrosAsync(
        Guid idEmpresa, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un catálogo maestro por ID
    /// </summary>
    Task<CatalogoMaestroResponse?> ObtenerCatalogoMaestroPorIdAsync(
        Guid id, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene detalles de un catálogo maestro
    /// </summary>
    Task<List<CatalogoDetalleResponse>?> ObtenerDetallesPorMaestroAsync(
        Guid idCatalogoMaestro, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene TODAS las plantillas HTML del certificado desde Affinity.
    /// Affinity puede retornar múltiples plantillas en el array html_content[].
    /// </summary>
    Task<List<string>?> ObtenerCertificadoAffinityAsync(
        long clientTypeId, 
        long planId, 
        long paymentTypeId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un catálogo de Affinity precargado en Redis/Catalogos
    /// (ej: planes, empresas, etc.)
    /// </summary>
    Task<string?> ObtenerCatalogoAffinityAsync(
        string nombreCatalogo,
        Dictionary<string, string>? parametros = null,
        CancellationToken cancellationToken = default);
}







