using SaludSa.Menu.Core.Aplicacion.DTOs;

namespace SaludSa.Menu.Core.Puertos.Entrada;

/// <summary>
/// Puerto de entrada para obtener componentes de UI
/// </summary>
public interface IObtenerComponentesServicio
{
    /// <summary>
    /// Obtiene los componentes de UI por sus IDs
    /// </summary>
    /// <param name="ids">Lista de IDs de componentes a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de componentes encontrados</returns>
    Task<IEnumerable<ComponenteUIDto>> ObtenerComponentesAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default);
}

