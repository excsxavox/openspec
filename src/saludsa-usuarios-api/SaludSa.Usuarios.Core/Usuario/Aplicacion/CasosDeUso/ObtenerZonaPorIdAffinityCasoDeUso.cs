using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una zona por su IdAffinity (tabla JerarquiaZonas).
/// El IdAffinity coincide con el valor que envía el frontend en los filtros de zonificación (region, zona).
/// </summary>
public class ObtenerZonaPorIdAffinityCasoDeUso : IObtenerZonaPorIdAffinityCasoDeUso
{
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso para obtener zona por IdAffinity.
    /// </summary>
    /// <param name="jerarquiaZonaRepositorio">Repositorio para acceso a zonas.</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones.</param>
    public ObtenerZonaPorIdAffinityCasoDeUso(
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene una zona por su IdAffinity.
    /// </summary>
    /// <param name="idAffinity">IdAffinity de la zona (coincide con el enviado por el frontend).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Detalle de la zona o null si no se encuentra.</returns>
    public async Task<ZonaDetalleDto?> EjecutarAsync(
        int idAffinity,
        CancellationToken cancellationToken = default)
    {
        if (idAffinity <= 0)
        {
            return null;
        }

        try
        {
            var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAffinityAsync(idAffinity, cancellationToken);

            if (zona == null)
            {
                return null;
            }

            return new ZonaDetalleDto(
                IdZona: zona.IdZona,
                IdCompania: zona.IdCompania,
                IdZonaPadre: zona.IdZonaPadre,
                TipoZona: zona.TipoZona,
                NombreZona: zona.NombreZona,
                RutaZona: zona.RutaZona,
                Nivel: zona.Nivel,
                Activo: zona.Activo
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener zona por IdAffinity", ex);
            return null;
        }
    }
}
