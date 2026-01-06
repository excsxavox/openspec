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
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo menú completo usando patrón Composite");
        }

        // 1. Obtener componentes desde el repositorio
        var componentes = await _repositorio.ObtenerTodosActivosYVisiblesAsync(cancellationToken);
        var componentesLista = componentes.ToList();

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = componentesLista.Count;
            _logger.LogInformation("Encontrados {Count} componentes activos y visibles", count);
        }

        // 2. Construir árbol usando Factory y patrón Composite
        var arbolComposite = ComponenteUIFactory.ConstruirArbolCompleto(componentesLista);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = arbolComposite.Count;
            _logger.LogInformation("Árbol Composite construido con {Count} elementos raíz", count);
        }

        // 3. Convertir a DTOs usando el método polimórfico ToMenuItemDto()
        var menu = arbolComposite
            .Select(componente => componente.ToMenuItemDto())
            .ToList();

        if (_logger.IsEnabled(LogLevel.Information))
        {
            var count = menu.Count;
            _logger.LogInformation("Menú convertido a DTOs con {Count} elementos raíz", count);
        }

        return menu;
    }
}

