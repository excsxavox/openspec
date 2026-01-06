using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener la jerarquía de lugares de una compañía usando el patrón Composite
/// </summary>
public class ObtenerJerarquiaLugaresCasoDeUso
{
    private readonly IServicioJerarquiaLugar _servicioJerarquiaLugar;
    private readonly ILogger<ObtenerJerarquiaLugaresCasoDeUso> _logger;

    public ObtenerJerarquiaLugaresCasoDeUso(
        IServicioJerarquiaLugar servicioJerarquiaLugar,
        ILogger<ObtenerJerarquiaLugaresCasoDeUso> logger)
    {
        _servicioJerarquiaLugar = servicioJerarquiaLugar;
        _logger = logger;
    }

    public async Task<JerarquiaLugaresRespuesta> EjecutarAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo jerarquía de lugares para IdCompania: {IdCompania}", idCompania);
        }

        if (idCompania == Guid.Empty)
        {
            throw new ArgumentException("El ID de compañía es requerido", nameof(idCompania));
        }

        try
        {
            // Construir la jerarquía usando el servicio de dominio
            var componentesLugar = await _servicioJerarquiaLugar.ConstruirJerarquiaPorCompaniaAsync(
                idCompania,
                cancellationToken);

            // Mapear componentes a DTOs con estructura anidada
            var lugaresDto = componentesLugar
                .Select(c => MapearComponenteADto(c))
                .ToList();

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var total = lugaresDto.Count;
                _logger.LogInformation("Jerarquía de lugares obtenida exitosamente. Total de raíces: {Total}", total);
            }

            return new JerarquiaLugaresRespuesta(
                IdCompania: idCompania,
                Lugares: lugaresDto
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

    private JerarquiaLugarDto MapearComponenteADto(ILugarComponente componente)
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
            Hijos: hijos.Any() ? hijos : null // null si no tiene hijos para mantener el JSON limpio
        );
    }
}

