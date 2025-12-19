namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Interface para cliente HTTP que consume el API de Catálogos Maestros/Detalles
/// </summary>
public interface ICatalogosApiClient
{
    /// <summary>
    /// Obtiene un catálogo completo (maestro + detalles) por código
    /// </summary>
    Task<CatalogoCompletoResponse?> ObtenerCatalogoCompletoAsync(
        string codigo, 
        Guid idEmpresa, 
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
}

