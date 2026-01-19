namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Cliente para consumir el microservicio de Catálogos
/// </summary>
public interface ICatalogosApiCliente
{
    Task<List<CatalogoResponse>> ObtenerCatalogosAsync(Guid idCompania);
    
    /// <summary>
    /// Obtiene un catálogo completo (catalogo + detalles) por su código
    /// </summary>
    Task<CatalogoCompletoResponse?> ObtenerCatalogoCompletoAsync(string codigo);
    
    /// <summary>
    /// Obtiene detalles de un catálogo por su ID
    /// </summary>
    Task<List<CatalogoDetalleResponse>> ObtenerDetallesPorCatalogoAsync(Guid idCatalogos);
}
