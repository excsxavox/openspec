using Microsoft.Extensions.Logging;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Dominio.Composite;
using SaludSa.Menu.Core.Puertos.Entrada;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.Aplicacion.Servicios;

/// <summary>
/// Servicio de aplicación para obtener el menú completo en formato jerárquico
/// Utiliza el patrón Composite para construir el árbol
/// </summary>
public class ObtenerMenuCompletoServicio : IObtenerMenuCompletoServicio
{
    private readonly IComponenteUIRepositorio _repositorio;
    private readonly ILogger<ObtenerMenuCompletoServicio> _logger;

    public ObtenerMenuCompletoServicio(
        IComponenteUIRepositorio repositorio,
        ILogger<ObtenerMenuCompletoServicio> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    public async Task<List<MenuItemDto>> ObtenerMenuCompletoAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Obteniendo menú completo usando patrón Composite");

        // 1. Obtener componentes desde el repositorio
        var componentes = await _repositorio.ObtenerTodosActivosYVisiblesAsync(cancellationToken);
        var componentesLista = componentes.ToList();

        _logger.LogInformation("Encontrados {Count} componentes activos y visibles", componentesLista.Count);

        // 2. Construir árbol usando Factory y patrón Composite
        var arbolComposite = ComponenteUIFactory.ConstruirArbolCompleto(componentesLista);

        _logger.LogInformation("Árbol Composite construido con {Count} elementos raíz", arbolComposite.Count);

        // 3. Convertir a DTOs usando el método polimórfico ToMenuItemDto()
        var menu = arbolComposite
            .Select(componente => componente.ToMenuItemDto())
            .ToList();

        _logger.LogInformation("Menú convertido a DTOs con {Count} elementos raíz", menu.Count);

        return menu;
    }
}

