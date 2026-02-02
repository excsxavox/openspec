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

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    /// <param name="logger">Logger para registro de eventos</param>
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
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = componentes.Count;
            _logger.LogInformation("Construyendo árbol recursivo con {Count} componentes", count);
        }

        // Crear diccionario de visibilidad por componente según el perfil
        var visibilidadPorComponente = perfilComponentes
            .ToDictionary(
                pc => pc.IdComponenteUI,
                pc => pc.EsVisible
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

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = raices.Count;
            _logger.LogInformation("Encontradas {Count} raíces", count);
        }

        // Construir árbol recursivamente
        var arbol = raices
            .Select(raiz => ConstruirNodo(raiz, hijosPorPadre, visibilidadPorComponente))
            .ToList();

        return arbol;
    }

    /// <summary>
    /// Construye un nodo del árbol de forma recursiva (Patrón Composite)
    /// </summary>
    private MenuItemDto ConstruirNodo(
        ComponenteMenuVO componente,
        Dictionary<Guid, List<ComponenteMenuVO>> hijosPorPadre,
        Dictionary<Guid, bool> visibilidadPorComponente)
    {
        var children = new List<MenuItemDto>();

        // 🔄 RECURSIÓN: Si tiene hijos, construirlos
        if (hijosPorPadre.TryGetValue(componente.Id, out var hijos))
        {
            foreach (var hijo in hijos)
            {
                var hijoDto = ConstruirNodo(hijo, hijosPorPadre, visibilidadPorComponente);
                children.Add(hijoDto);
            }

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                var codigo = componente.Codigo;
                var count = children.Count;
                _logger.LogDebug("Componente {Codigo} tiene {Count} hijos", codigo, count);
            }
        }

        // Obtener visibilidad del perfil para este componente (si no está en el diccionario, usar la visibilidad global)
        var esVisiblePerfil = visibilidadPorComponente.GetValueOrDefault(componente.Id, componente.EsVisible);
        
        // Solo incluir si está visible tanto globalmente como en el perfil
        var esVisibleFinal = componente.EsVisible && esVisiblePerfil;

        return new MenuItemDto(
            componente.Id,
            componente.Codigo,
            componente.Nombre,
            componente.Icono,
            componente.Ruta,
            componente.Orden,
            esVisibleFinal,
            null, // AccionesPermitidas ya no se usa, mantener null para compatibilidad
            children  // Lista de hijos (puede estar vacía si es hoja)
        );
    }
}

