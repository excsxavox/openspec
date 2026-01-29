using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener la jerarquía de lugares de un tenant (relación de negocio) usando el patrón Composite
/// NOTA: idCompania ahora representa IdTenant de CompaniaNegocio
/// </summary>
public class ObtenerJerarquiaLugaresCasoDeUso
{
    private readonly IServicioJerarquiaLugar _servicioJerarquiaLugar;
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;
    private readonly ObtenerJerarquiaZonasCasoDeUso _obtenerJerarquiaZonasCasoDeUso;
    private readonly ILogger<ObtenerJerarquiaLugaresCasoDeUso> _logger;

    public ObtenerJerarquiaLugaresCasoDeUso(
        IServicioJerarquiaLugar servicioJerarquiaLugar,
        ICompaniaNegocioRepositorio companiaNegocioRepositorio,
        ObtenerJerarquiaZonasCasoDeUso obtenerJerarquiaZonasCasoDeUso,
        ILogger<ObtenerJerarquiaLugaresCasoDeUso> logger)
    {
        _servicioJerarquiaLugar = servicioJerarquiaLugar;
        _companiaNegocioRepositorio = companiaNegocioRepositorio;
        _obtenerJerarquiaZonasCasoDeUso = obtenerJerarquiaZonasCasoDeUso;
        _logger = logger;
    }

    public async Task<JerarquiaLugaresRespuesta> EjecutarAsync(
        Guid idCompania, // NOTA: Ahora representa IdTenant de CompaniaNegocio
        CancellationToken cancellationToken = default)
    {
        if (idCompania == Guid.Empty)
        {
            throw new ArgumentException("El ID del tenant (IdTenant) es requerido", nameof(idCompania));
        }

        try
        {
            // Construir la jerarquía de lugares usando el servicio de dominio
            var componentesLugar = await _servicioJerarquiaLugar.ConstruirJerarquiaPorCompaniaAsync(
                idCompania,
                cancellationToken);

            // Mapear componentes a DTOs con estructura anidada
            var lugaresDto = componentesLugar
                .Select(c => MapearComponenteADto(c))
                .ToList();

            // Obtener jerarquía de zonas
            var jerarquiaZonasRespuesta = await _obtenerJerarquiaZonasCasoDeUso.EjecutarAsync(
                idCompania,
                cancellationToken);

            // Obtener IdAffinity de CompaniaNegocio
            var companiaNegocio = await _companiaNegocioRepositorio.ObtenerPorIdAsync(idCompania, cancellationToken);
            var idAffinity = companiaNegocio?.IdAffinity;

            return new JerarquiaLugaresRespuesta(
                IdCompania: idCompania,
                IdAffinity: idAffinity,
                Lugares: lugaresDto,
                Zonas: jerarquiaZonasRespuesta.Zonas
            );
        }
        catch (InvalidOperationException ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Error al obtener jerarquía de lugares para IdCompania: {IdCompania}", idCompania);
            }
            throw new EntidadNoEncontradaExcepcion("Lugares", $"No se encontraron lugares para la compañía {idCompania}");
        }
    }

    private static JerarquiaLugarDto MapearComponenteADto(ILugarComponente componente)
    {
        var hijos = new List<JerarquiaLugarDto>();

        // Si es un composite, mapear los hijos recursivamente
        if (componente is LugarComposite composite)
        {
            hijos = composite.ObtenerHijos()
                .Select(hijo => MapearComponenteADto(hijo))
                .ToList();
        }

        return new JerarquiaLugarDto(
            IdLugar: componente.IdLugar,
            IdCompania: componente.IdCompania,
            IdZona: componente.IdZona,
            IdLugarPadre: componente.IdLugarPadre,
            CodigoLugar: componente.CodigoLugar,
            NombreLugar: componente.NombreLugar,
            Activo: componente.Activo,
            Hijos: hijos.Count > 0 ? hijos : null // null si no tiene hijos para mantener el JSON limpio
        );
    }
}

