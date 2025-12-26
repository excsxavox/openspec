using Microsoft.Extensions.Logging;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Puertos.Entrada;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.Aplicacion.Servicios;

/// <summary>
/// Servicio de aplicación para obtener componentes de UI
/// </summary>
public class ObtenerComponentesServicio : IObtenerComponentesServicio
{
    private readonly IComponenteUIRepositorio _repositorio;
    private readonly ILogger<ObtenerComponentesServicio> _logger;

    public ObtenerComponentesServicio(
        IComponenteUIRepositorio repositorio,
        ILogger<ObtenerComponentesServicio> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    public async Task<IEnumerable<ComponenteUIDto>> ObtenerComponentesAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Obteniendo {Count} componentes", ids.Count());

        var componentes = await _repositorio.ObtenerPorIdsAsync(ids, cancellationToken);

        _logger.LogInformation("Encontrados {Count} componentes", componentes.Count());

        return componentes.Select(c => new ComponenteUIDto
        {
            Id = c.IdComponenteUI,
            Codigo = c.CodigoComponente,
            Nombre = c.NombreComponente,
            Icono = c.Icono ?? string.Empty,
            Ruta = c.Ruta ?? string.Empty,
            Orden = c.Orden,
            EsVisible = c.EsVisible,
            Activo = c.Activo,
            IdPadre = c.IdComponentePadre
        });
    }
}

