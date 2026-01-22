using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Api.PuntosFinales.Lugar.v1;

/// <summary>
/// Controlador para gestión de lugares jerárquicos
/// </summary>
[ApiController]
[Route("api/lugares/v1")]
[Produces("application/json")]
[Authorize]
public class LugarControlador : ControllerBase
{
    private readonly ObtenerJerarquiaLugaresCasoDeUso _obtenerJerarquiaLugaresCasoDeUso;
    private readonly ObtenerLugarPorIdCasoDeUso _obtenerLugarPorIdCasoDeUso;
    private readonly ILogger<LugarControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public LugarControlador(
        ObtenerJerarquiaLugaresCasoDeUso obtenerJerarquiaLugaresCasoDeUso,
        ObtenerLugarPorIdCasoDeUso obtenerLugarPorIdCasoDeUso,
        ILogger<LugarControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _obtenerJerarquiaLugaresCasoDeUso = obtenerJerarquiaLugaresCasoDeUso;
        _obtenerLugarPorIdCasoDeUso = obtenerLugarPorIdCasoDeUso;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Obtiene todas las lugares jerárquicos de una compañía usando el patrón Composite
    /// </summary>
    /// <remarks>
    /// Si no se proporciona idCompania, se obtiene del token JWT.
    /// El token debe incluirse en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="idCompania">ID de la compañía (opcional, se toma del token si no se proporciona)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Jerarquía completa de lugares de la compañía</returns>
    /// <response code="200">Jerarquía de lugares obtenida exitosamente</response>
    /// <response code="400">Error de validación (idCompania inválido o no encontrado en token)</response>
    /// <response code="404">No se encontraron lugares para la compañía</response>
    [HttpGet("compania/{idCompania?}")]
    [ProducesResponseType(typeof(RespuestaApi<JerarquiaLugaresRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerJerarquiaLugares(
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

            _loggerEventGrid.Info("Solicitud de jerarquía de lugares", new Dictionary<string, string>
            {
                { "Accion", "ObtenerJerarquiaLugares" },
                { "IdCompania", idCompaniaFinal.ToString() }
            });

            var resultado = await _obtenerJerarquiaLugaresCasoDeUso.EjecutarAsync(idCompaniaFinal, cancellationToken);

            _loggerEventGrid.Info("Jerarquía de lugares obtenida exitosamente", new Dictionary<string, string>
            {
                { "IdCompania", idCompaniaFinal.ToString() },
                { "TotalRaices", resultado.Lugares.Count.ToString() }
            });

            return this.Ok(resultado, "Jerarquía de lugares obtenida exitosamente");
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Error de validación al obtener jerarquía de lugares");
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            _logger.LogWarning(ex, "Lugares no encontrados");
            return this.NotFound("Lugares no encontrados", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener jerarquía de lugares");
            return this.ErrorDesdeExcepcion(ex, "Error al obtener la jerarquía de lugares");
        }
    }

    /// <summary>
    /// Obtiene un lugar por su ID con su información completa
    /// </summary>
    /// <param name="idLugar">ID del lugar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Detalle del lugar</returns>
    /// <response code="200">Lugar obtenido exitosamente</response>
    /// <response code="404">Lugar no encontrado</response>
    [HttpGet("{idLugar}")]
    [ProducesResponseType(typeof(RespuestaApi<LugarDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerLugarPorId(
        [FromRoute] Guid idLugar,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Solicitud de lugar por ID", new Dictionary<string, string>
            {
                { "Accion", "ObtenerLugarPorId" },
                { "IdLugar", idLugar.ToString() }
            });

            var resultado = await _obtenerLugarPorIdCasoDeUso.EjecutarAsync(idLugar, cancellationToken);

            _loggerEventGrid.Info("Lugar obtenido exitosamente", new Dictionary<string, string>
            {
                { "IdLugar", idLugar.ToString() },
                { "NombreLugar", resultado.NombreLugar }
            });

            return this.Ok(resultado, "Lugar obtenido exitosamente");
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Error de validación al obtener lugar por ID");
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            _logger.LogWarning(ex, "Lugar no encontrado");
            return this.NotFound("Lugar no encontrado", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener lugar por ID");
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el lugar");
        }
    }
}

