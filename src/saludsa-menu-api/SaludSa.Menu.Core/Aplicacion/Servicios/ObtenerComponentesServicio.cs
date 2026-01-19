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

    public ObtenerComponentesServicio(
        IComponenteUIRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IEnumerable<ComponenteUIDto>> ObtenerComponentesAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var componentes = await _repositorio.ObtenerPorIdsAsync(ids, cancellationToken);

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

