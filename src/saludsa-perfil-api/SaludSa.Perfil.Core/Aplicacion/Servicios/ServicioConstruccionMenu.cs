using Microsoft.Extensions.Logging;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Core.Dominio.ValueObjects;

namespace SaludSa.Perfil.Core.Aplicacion.Servicios;

/// <summary>
/// Servicio del dominio que construye el árbol de menú de forma recursiva
/// </summary>
public class ServicioConstruccionMenu
{
    private readonly ILogger<ServicioConstruccionMenu> _logger;

    public ServicioConstruccionMenu(ILogger<ServicioConstruccionMenu> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Construye el árbol de menú de forma recursiva aplicando filtros del perfil
    /// </summary>
    public List<MenuItemDto> ConstruirArbolRecursivo(
        List<ComponenteMenuVO> componentes,
        List<PerfilComponenteUI> perfilComponentes)
    {
        _logger.LogInformation("Construyendo árbol recursivo con {Count} componentes", componentes.Count);

        // Crear diccionario de acciones permitidas por componente
        var accionesPorComponente = perfilComponentes
            .ToDictionary(
                pc => pc.IdComponenteUI,
                pc => pc.AccionesPermitidas
            );

        // Filtrar solo componentes visibles y activos
        var componentesFiltrados = componentes
            .Where(c => c.EsVisible && c.Activo)
            .ToList();

        // Agrupar hijos por padre
        var hijosPorPadre = componentesFiltrados
            .Where(c => c.IdComponentePadre.HasValue)
            .GroupBy(c => c.IdComponentePadre!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(c => c.Orden).ToList());

        // Obtener raíces (sin padre)
        var raices = componentesFiltrados
            .Where(c => !c.IdComponentePadre.HasValue)
            .OrderBy(c => c.Orden)
            .ToList();

        _logger.LogInformation("Encontradas {Count} raíces", raices.Count);

        // Construir árbol recursivamente
        var arbol = raices
            .Select(raiz => ConstruirNodo(raiz, hijosPorPadre, accionesPorComponente))
            .ToList();

        return arbol;
    }

    /// <summary>
    /// Construye un nodo del árbol de forma recursiva (Patrón Composite)
    /// </summary>
    private MenuItemDto ConstruirNodo(
        ComponenteMenuVO componente,
        Dictionary<Guid, List<ComponenteMenuVO>> hijosPorPadre,
        Dictionary<Guid, string?> accionesPorComponente)
    {
        var children = new List<MenuItemDto>();

        // 🔄 RECURSIÓN: Si tiene hijos, construirlos
        if (hijosPorPadre.TryGetValue(componente.Id, out var hijos))
        {
            foreach (var hijo in hijos)
            {
                var hijoDto = ConstruirNodo(hijo, hijosPorPadre, accionesPorComponente);
                children.Add(hijoDto);
            }

            _logger.LogDebug("Componente {Codigo} tiene {Count} hijos", componente.Codigo, children.Count);
        }

        // Obtener acciones permitidas para este componente
        var acciones = accionesPorComponente.GetValueOrDefault(componente.Id);

        return new MenuItemDto(
            componente.Id,
            componente.Codigo,
            componente.Nombre,
            componente.Icono,
            componente.Ruta,
            componente.Orden,
            componente.EsVisible,
            acciones,
            children  // Lista de hijos (puede estar vacía si es hoja)
        );
    }
}

