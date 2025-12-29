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

    public ComponenteUIRepositorio(MenuContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<IEnumerable<ComponenteUI>> ObtenerPorIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.ComponentesUI
            .Where(c => ids.Contains(c.IdComponenteUI))
            .OrderBy(c => c.Orden)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ComponenteUI>> ObtenerTodosActivosYVisiblesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _contexto.ComponentesUI
            .Where(c => c.Activo && c.EsVisible)
            .OrderBy(c => c.Orden)
            .ToListAsync(cancellationToken);
    }
}

