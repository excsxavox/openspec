namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Cliente para consumir el microservicio de Catálogos
/// </summary>
public interface ICatalogosApiCliente
{
    /// <summary>
    /// Obtiene todos los catálogos maestros de una empresa
    /// </summary>
    Task<List<CatalogoMaestroResponse>> ObtenerCatalogosMaestrosAsync(Guid idEmpresa);

    /// <summary>
    /// Obtiene un catálogo completo (maestro + detalles) por código
    /// </summary>
    Task<CatalogoCompletoResponse?> ObtenerCatalogoCompletoAsync(string codigo);

    /// <summary>
    /// Obtiene los detalles de un catálogo maestro
    /// </summary>
    Task<List<CatalogoDetalleResponse>> ObtenerDetallesPorMaestroAsync(Guid idCatalogoMaestro);
}

