using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestionar detalles de catálogos
/// </summary>
public interface ICatalogoDetalleRepositorio
{
    Task<CatalogoDetalle?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<CatalogoDetalle>> ObtenerPorCatalogoAsync(Guid idCatalogos, CancellationToken cancellationToken = default);
    Task<IEnumerable<CatalogoDetalle>> ObtenerPorCodigoCatalogoAsync(string codigoCatalogo, Guid idCompania, CancellationToken cancellationToken = default);
    Task<IEnumerable<CatalogoDetalle>> ObtenerActivosPorCatalogoAsync(Guid idCatalogos, CancellationToken cancellationToken = default);
    Task<IEnumerable<CatalogoDetalle>> ObtenerPorPadreAsync(Guid? idCatalogoDetallePadre, CancellationToken cancellationToken = default);
    Task<IEnumerable<CatalogoDetalle>> ObtenerRaicesPorCatalogoAsync(Guid idCatalogos, CancellationToken cancellationToken = default);
    Task<CatalogoDetalle> CrearAsync(CatalogoDetalle detalle, CancellationToken cancellationToken = default);
    Task<CatalogoDetalle> ActualizarAsync(CatalogoDetalle detalle, CancellationToken cancellationToken = default);
    Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default);
}

