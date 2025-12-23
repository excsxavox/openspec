using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestionar detalles de catálogos
/// </summary>
public interface ICatalogoDetalleRepositorio
{
    Task<CatalogoDetalle?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<CatalogoDetalle>> ObtenerPorMaestroAsync(Guid idCatalogoMaestro, CancellationToken cancellationToken = default);
    Task<IEnumerable<CatalogoDetalle>> ObtenerPorCodigoMaestroAsync(string codigoMaestro, Guid idEmpresa, CancellationToken cancellationToken = default);
    Task<IEnumerable<CatalogoDetalle>> ObtenerActivosPorMaestroAsync(Guid idCatalogoMaestro, CancellationToken cancellationToken = default);
    Task<IEnumerable<CatalogoDetalle>> ObtenerPorNivelAsync(Guid idCatalogoMaestro, int nivel, CancellationToken cancellationToken = default);
    Task<CatalogoDetalle> CrearAsync(CatalogoDetalle detalle, CancellationToken cancellationToken = default);
    Task<CatalogoDetalle> ActualizarAsync(CatalogoDetalle detalle, CancellationToken cancellationToken = default);
    Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default);
}

