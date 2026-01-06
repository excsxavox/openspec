using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener la jerarquía de zonas de una compañía usando el patrón Composite
/// </summary>
public class ObtenerJerarquiaZonasCasoDeUso
{
    private readonly IServicioJerarquiaZona _servicioJerarquiaZona;
    private readonly ILogger<ObtenerJerarquiaZonasCasoDeUso> _logger;

    public ObtenerJerarquiaZonasCasoDeUso(
        IServicioJerarquiaZona servicioJerarquiaZona,
        ILogger<ObtenerJerarquiaZonasCasoDeUso> logger)
    {
        _servicioJerarquiaZona = servicioJerarquiaZona;
        _logger = logger;
    }

    public async Task<JerarquiaZonasRespuesta> EjecutarAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo jerarquía de zonas para IdCompania: {IdCompania}", idCompania);
        }

        if (idCompania == Guid.Empty)
        {
            throw new ArgumentException("El ID de compañía es requerido", nameof(idCompania));
        }

        try
        {
            // Construir la jerarquía usando el servicio de dominio
            var componentesZona = await _servicioJerarquiaZona.ConstruirJerarquiaPorCompaniaAsync(
                idCompania,
                cancellationToken);

            // Mapear componentes a DTOs con estructura anidada
            var zonasDto = componentesZona
                .Select(c => MapearComponenteADto(c))
                .ToList();

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var total = zonasDto.Count;
                _logger.LogInformation("Jerarquía de zonas obtenida exitosamente. Total de raíces: {Total}", total);
            }

            return new JerarquiaZonasRespuesta(
                IdCompania: idCompania,
                Zonas: zonasDto
            );
        }
        catch (InvalidOperationException ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error al obtener jerarquía de zonas para IdCompania: {IdCompania}", idCompania);
            }
            throw new EntidadNoEncontradaExcepcion("Zonas", $"No se encontraron zonas para la compañía {idCompania}");
        }
    }

    private JerarquiaZonaDto MapearComponenteADto(IZonaComponente componente)
    {
        var hijos = new List<JerarquiaZonaDto>();

        // Si es un composite, mapear los hijos recursivamente
        if (componente is ZonaComposite composite)
        {
            hijos = composite.ObtenerHijos()
                .Select(hijo => MapearComponenteADto(hijo))
                .ToList();
        }

        return new JerarquiaZonaDto(
            IdZona: componente.IdZona,
            IdCompania: componente.IdCompania,
            IdZonaPadre: componente.IdZonaPadre,
            TipoZona: componente.TipoZona,
            NombreZona: componente.NombreZona,
            RutaZona: componente.RutaZona,
            Nivel: componente.Nivel,
            Activo: componente.Activo,
            Hijos: hijos.Any() ? hijos : null // null si no tiene hijos para mantener el JSON limpio
        );
    }
}

