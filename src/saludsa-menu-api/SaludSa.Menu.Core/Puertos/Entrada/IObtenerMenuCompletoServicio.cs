using SaludSa.Menu.Core.Aplicacion.DTOs;

namespace SaludSa.Menu.Core.Puertos.Entrada;

/// <summary>
/// Puerto de entrada para obtener el menú completo en formato jerárquico
/// </summary>
public interface IObtenerMenuCompletoServicio
{
    /// <summary>
    /// Obtiene el menú completo con estructura jerárquica recursiva
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de items de menú en formato jerárquico</returns>
    Task<List<MenuItemDto>> ObtenerMenuCompletoAsync(
        CancellationToken cancellationToken = default);
}

