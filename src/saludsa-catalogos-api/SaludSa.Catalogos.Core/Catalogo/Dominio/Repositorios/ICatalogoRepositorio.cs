using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;

/// <summary>
/// Repositorio para gestionar catálogos
/// </summary>
public interface ICatalogoRepositorio
{
    Task<Entidades.Catalogo?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Entidades.Catalogo?> ObtenerPorCodigoAsync(string codigo, Guid? idCompania, CancellationToken cancellationToken = default);
    Task<IEnumerable<Entidades.Catalogo>> ObtenerTodosAsync(Guid? idCompania, CancellationToken cancellationToken = default);
    Task<IEnumerable<Entidades.Catalogo>> ObtenerActivosAsync(Guid? idCompania, CancellationToken cancellationToken = default);
    Task<Entidades.Catalogo> CrearAsync(Entidades.Catalogo catalogo, CancellationToken cancellationToken = default);
    Task<Entidades.Catalogo> ActualizarAsync(Entidades.Catalogo catalogo, CancellationToken cancellationToken = default);
    Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default);
}

