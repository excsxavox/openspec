using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener la jerarquía de zonas de un tenant (relación de negocio) usando el patrón Composite
/// NOTA: idCompania ahora representa IdTenant de CompaniaNegocio
/// </summary>
public class ObtenerJerarquiaZonasCasoDeUso : IObtenerJerarquiaZonasCasoDeUso
{
    private readonly IServicioJerarquiaZona _servicioJerarquiaZona;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso para obtener jerarquía de zonas
    /// </summary>
    /// <param name="servicioJerarquiaZona">Servicio para construcción de jerarquía de zonas</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones</param>
    public ObtenerJerarquiaZonasCasoDeUso(
        IServicioJerarquiaZona servicioJerarquiaZona,
        ILoggerPort loggerEventGrid)
    {
        _servicioJerarquiaZona = servicioJerarquiaZona ?? throw new ArgumentNullException(nameof(servicioJerarquiaZona));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta el caso de uso para obtener la jerarquía completa de zonas de un tenant
    /// </summary>
    /// <param name="idCompania">ID del tenant (IdTenant de CompaniaNegocio)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con la jerarquía completa de zonas</returns>
    /// <exception cref="ArgumentException">Si el ID del tenant es inválido</exception>
    /// <exception cref="EntidadNoEncontradaException">Si no se encuentran zonas para la compañía</exception>
    public async Task<JerarquiaZonasRespuesta> EjecutarAsync(
        Guid idCompania, // NOTA: Ahora representa IdTenant de CompaniaNegocio
        CancellationToken cancellationToken = default)
    {
        if (idCompania == Guid.Empty)
        {
            throw new ArgumentException("El ID del tenant (IdTenant) es requerido", nameof(idCompania));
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

            return new JerarquiaZonasRespuesta(
                IdCompania: idCompania,
                Zonas: zonasDto
            );
        }
        catch (InvalidOperationException ex)
        {
            _loggerEventGrid.Error("Error al obtener jerarquía de zonas", ex);
            throw new ErrorOperacionException("Error al obtener la jerarquía de zonas", ex);
        }
    }

    private static JerarquiaZonaDto MapearComponenteADto(IZonaComponente componente)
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
            IdAffinity: componente.IdAffinity,
            Hijos: hijos.Count > 0 ? hijos : null // null si no tiene hijos para mantener el JSON limpio
        );
    }
}

