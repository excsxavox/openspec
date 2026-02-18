using Microsoft.EntityFrameworkCore;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Salida;
using SaludSa.Menu.Infraestructura.Persistencia;

namespace SaludSa.Menu.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de componentes de UI
/// </summary>
public class ComponenteUIRepositorio : IComponenteUIRepositorio
{
    private readonly MenuContextoDb _contexto;

    /// <summary>
    /// Constructor del repositorio
    /// </summary>
    /// <param name="contexto">Contexto de base de datos</param>
    public ComponenteUIRepositorio(MenuContextoDb contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Obtiene componentes UI por sus IDs
    /// </summary>
    /// <param name="ids">Lista de IDs de componentes</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de componentes encontrados, ordenados por orden</returns>
    public async Task<IEnumerable<ComponenteUI>> ObtenerPorIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.ComponentesUI
            .Where(c => ids.Contains(c.IdComponenteUI))
            .OrderBy(c => c.Orden)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene todos los componentes activos y visibles
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de componentes activos y visibles, ordenados por orden</returns>
    public async Task<IEnumerable<ComponenteUI>> ObtenerTodosActivosYVisiblesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _contexto.ComponentesUI
            .Where(c => c.Activo && c.EsVisible)
            .OrderBy(c => c.Orden)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene un componente UI por su código
    /// </summary>
    /// <param name="codigoComponente">Código del componente a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Componente UI encontrado, o null si no existe</returns>
    public async Task<ComponenteUI?> ObtenerPorCodigoAsync(
        string codigoComponente,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.ComponentesUI
            .FirstOrDefaultAsync(c => c.CodigoComponente == codigoComponente, cancellationToken);
    }
}

