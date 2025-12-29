using SaludSa.Menu.Core.Dominio.Entidades;

namespace SaludSa.Menu.Core.Puertos.Salida;

/// <summary>
/// Puerto de salida para acceso a datos de componentes de UI
/// </summary>
public interface IComponenteUIRepositorio
{
    /// <summary>
    /// Obtiene los componentes por sus IDs
    /// </summary>
    /// <param name="ids">Lista de IDs de componentes</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de componentes ordenados por Orden</returns>
    Task<IEnumerable<ComponenteUI>> ObtenerPorIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los componentes activos y visibles
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de componentes ordenados por Orden</returns>
    Task<IEnumerable<ComponenteUI>> ObtenerTodosActivosYVisiblesAsync(
        CancellationToken cancellationToken = default);
}

