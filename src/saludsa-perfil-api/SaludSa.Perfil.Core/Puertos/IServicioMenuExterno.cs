using SaludSa.Perfil.Core.Dominio.ValueObjects;

namespace SaludSa.Perfil.Core.Puertos;

/// <summary>
/// Puerto para obtener la información de componentes de menú desde un servicio externo.
/// </summary>
public interface IServicioMenuExterno
{
    /// <summary>
    /// Obtiene una lista de componentes de menú por sus IDs.
    /// </summary>
    /// <param name="idsComponentes">Lista de IDs de los componentes a obtener.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de Value Objects de ComponenteMenuVO.</returns>
    Task<List<ComponenteMenuVO>> ObtenerComponentesPorIdsAsync(
        List<Guid> idsComponentes,
        CancellationToken cancellationToken = default);
}

