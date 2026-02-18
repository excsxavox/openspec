using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una zona por su IdAffinity (tabla JerarquiaZonas).
/// El IdAffinity coincide con el valor que envía el frontend en los filtros de zonificación (region, zona).
/// </summary>
public class ObtenerZonaPorIdAffinityCasoDeUso
{
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILogger<ObtenerZonaPorIdAffinityCasoDeUso> _logger;

    /// <summary>
    /// Constructor del caso de uso para obtener zona por IdAffinity.
    /// </summary>
    /// <param name="jerarquiaZonaRepositorio">Repositorio para acceso a zonas.</param>
    /// <param name="logger">Logger para registro de eventos.</param>
    public ObtenerZonaPorIdAffinityCasoDeUso(
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILogger<ObtenerZonaPorIdAffinityCasoDeUso> logger)
    {
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio ?? throw new ArgumentNullException(nameof(jerarquiaZonaRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener zona por IdAffinity: {IdAffinity}", idAffinity);
            }

            return null;
        }
    }
}
