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

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    /// <param name="repositorio">Repositorio para acceso a componentes UI</param>
    public ObtenerComponentesServicio(
        IComponenteUIRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    /// <summary>
    /// Obtiene componentes de UI por sus IDs
    /// </summary>
    /// <param name="ids">Lista de IDs de componentes a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de componentes encontrados</returns>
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

