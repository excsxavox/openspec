using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Api.PuntosFinales.Zona.v1;

/// <summary>
/// Controlador para gestión de zonas jerárquicas
/// </summary>
[ApiController]
[Route("api/zonas/v1")]
[Produces("application/json")]
[Authorize]
public class ZonaControlador : ControllerBase
{
    private readonly ObtenerJerarquiaZonasCasoDeUso _obtenerJerarquiaZonasCasoDeUso;
    private readonly ObtenerZonaPorIdCasoDeUso _obtenerZonaPorIdCasoDeUso;
    private readonly ILogger<ZonaControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public ZonaControlador(
        ObtenerJerarquiaZonasCasoDeUso obtenerJerarquiaZonasCasoDeUso,
        ObtenerZonaPorIdCasoDeUso obtenerZonaPorIdCasoDeUso,
        ILogger<ZonaControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _obtenerJerarquiaZonasCasoDeUso = obtenerJerarquiaZonasCasoDeUso;
        _obtenerZonaPorIdCasoDeUso = obtenerZonaPorIdCasoDeUso;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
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
            // Si no viene idCompania en la ruta, obtenerlo del token
            Guid idCompaniaFinal;
            
            if (idCompania.HasValue && idCompania.Value != Guid.Empty)
            {
                idCompaniaFinal = idCompania.Value;
            }
            else
            {
                var idCompaniaDelToken = User.ObtenerIdCompania();
                
                if (!idCompaniaDelToken.HasValue)
                {
                    _logger.LogWarning("No se encontró IdCompania ni en la ruta ni en el token del usuario");
                    return this.BadRequest(
                        "IdCompania requerido", 
                        "No se encontró información de compañía en el token y no se proporcionó en la ruta");
                }
                
                idCompaniaFinal = idCompaniaDelToken.Value;
            }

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
            _logger.LogWarning(ex, "Error de validación al obtener jerarquía de zonas");
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            _logger.LogWarning(ex, "Zonas no encontradas");
            return this.NotFound("Zonas no encontradas", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener jerarquía de zonas");
            return this.ErrorDesdeExcepcion(ex, "Error al obtener la jerarquía de zonas");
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
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Error de validación al obtener zona por ID");
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            _logger.LogWarning(ex, "Zona no encontrada");
            return this.NotFound("Zona no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener zona por ID");
            return this.ErrorDesdeExcepcion(ex, "Error al obtener la zona");
        }
    }
}

