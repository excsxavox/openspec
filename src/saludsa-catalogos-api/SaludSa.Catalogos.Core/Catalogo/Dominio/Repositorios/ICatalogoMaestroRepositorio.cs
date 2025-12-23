using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestionar catálogos maestros
/// </summary>
public interface ICatalogoMaestroRepositorio
{
    Task<CatalogoMaestro?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CatalogoMaestro?> ObtenerPorCodigoAsync(string codigo, Guid? idEmpresa = null, CancellationToken cancellationToken = default);
    Task<IEnumerable<CatalogoMaestro>> ObtenerTodosAsync(Guid idEmpresa, CancellationToken cancellationToken = default);
    Task<IEnumerable<CatalogoMaestro>> ObtenerActivosAsync(Guid idEmpresa, CancellationToken cancellationToken = default);
    Task<CatalogoMaestro> CrearAsync(CatalogoMaestro catalogo, CancellationToken cancellationToken = default);
    Task<CatalogoMaestro> ActualizarAsync(CatalogoMaestro catalogo, CancellationToken cancellationToken = default);
    Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default);
}

