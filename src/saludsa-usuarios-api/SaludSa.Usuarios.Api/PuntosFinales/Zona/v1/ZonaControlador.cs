using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using SaludSa.Usuarios.Api.PuntosFinales;

namespace SaludSa.Usuarios.Api.PuntosFinales.Zona.v1;

/// <summary>
/// Controlador para gestión de zonas jerárquicas
/// </summary>
[ApiController]
[Route("api/zonas/v1")]
[Produces("application/json")]
[Authorize]
public class ZonaControlador : JerarquiaControladorBase<ZonaControlador>
{
    private readonly ObtenerJerarquiaZonasCasoDeUso _obtenerJerarquiaZonasCasoDeUso;
    private readonly ObtenerZonaPorIdCasoDeUso _obtenerZonaPorIdCasoDeUso;

    public ZonaControlador(
        ObtenerJerarquiaZonasCasoDeUso obtenerJerarquiaZonasCasoDeUso,
        ObtenerZonaPorIdCasoDeUso obtenerZonaPorIdCasoDeUso,
        ILogger<ZonaControlador> logger,
        ILoggerPort loggerEventGrid)
        : base(logger, loggerEventGrid)
    {
        _obtenerJerarquiaZonasCasoDeUso = obtenerJerarquiaZonasCasoDeUso;
        _obtenerZonaPorIdCasoDeUso = obtenerZonaPorIdCasoDeUso;
    }

    /// <summary>
    /// Obtiene todas las zonas jerárquicas de una compañía usando el patrón Composite
    /// </summary>
    /// <remarks>
    /// Si no se proporciona idCompania, se obtiene del token JWT.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="idCompania">ID de la compañía (opcional, se toma del token si no se proporciona)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Jerarquía completa de zonas de la compañía</returns>
    /// <response code="200">Jerarquía de zonas obtenida exitosamente</response>
    /// <response code="400">Error de validación (idCompania inválido o no encontrado en token)</response>
    /// <response code="404">No se encontraron zonas para la compañía</response>
    [HttpGet("compania/{idCompania?}")]
    [ProducesResponseType(typeof(RespuestaApi<JerarquiaZonasRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerJerarquiaZonas(
        [FromRoute] Guid? idCompania = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idCompaniaFinal = ObtenerIdCompania(idCompania);

            _loggerEventGrid.Info("Solicitud de jerarquía de zonas", new Dictionary<string, string>
            {
                { "Accion", "ObtenerJerarquiaZonas" },
                { "IdCompania", idCompaniaFinal.ToString() }
            });

            var resultado = await _obtenerJerarquiaZonasCasoDeUso.EjecutarAsync(idCompaniaFinal, cancellationToken);

            _loggerEventGrid.Info("Jerarquía de zonas obtenida exitosamente", new Dictionary<string, string>
            {
                { "IdCompania", idCompaniaFinal.ToString() },
                { "TotalRaices", resultado.Zonas.Count.ToString() }
            });

            return this.Ok(resultado, "Jerarquía de zonas obtenida exitosamente");
        }
        catch (ArgumentException ex)
        {
            LogWarningValidacion(ex, "obtener jerarquía de zonas");
            return this.BadRequest("IdCompania requerido", ex.Message);
        }
        catch (Exception ex)
        {
            return ManejarExcepcion(ex, "Error al obtener la jerarquía de zonas");
        }
    }

    /// <summary>
    /// Obtiene una zona por su ID con su información completa
    /// </summary>
    /// <param name="idZona">ID de la zona</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Detalle de la zona</returns>
    /// <response code="200">Zona obtenida exitosamente</response>
    /// <response code="404">Zona no encontrada</response>
    [HttpGet("{idZona}")]
    [ProducesResponseType(typeof(RespuestaApi<ZonaDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerZonaPorId(
        [FromRoute] Guid idZona,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Solicitud de zona por ID", new Dictionary<string, string>
            {
                { "Accion", "ObtenerZonaPorId" },
                { "IdZona", idZona.ToString() }
            });

            var resultado = await _obtenerZonaPorIdCasoDeUso.EjecutarAsync(idZona, cancellationToken);

            _loggerEventGrid.Info("Zona obtenida exitosamente", new Dictionary<string, string>
            {
                { "IdZona", idZona.ToString() },
                { "NombreZona", resultado.NombreZona }
            });

            return this.Ok(resultado, "Zona obtenida exitosamente");
        }
        catch (Exception ex)
        {
            return ManejarExcepcion(ex, "Error al obtener la zona");
        }
    }
}

