using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

/// <summary>
/// Controlador para obtener zonas por ID bajo la ruta /api/usuarios/v1/zona
/// </summary>
[ApiController]
[Route("api/usuarios/v1/zona")]
[Produces("application/json")]
[Authorize]
public class ZonaUsuarioControlador : ControllerBase
{
    private readonly ObtenerZonaPorIdCasoDeUso _obtenerZonaPorIdCasoDeUso;
    private readonly ILogger<ZonaUsuarioControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del controlador de zonas de usuario
    /// </summary>
    /// <param name="obtenerZonaPorIdCasoDeUso">Caso de uso para obtener zona por ID</param>
    /// <param name="logger">Logger estándar</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ZonaUsuarioControlador(
        ObtenerZonaPorIdCasoDeUso obtenerZonaPorIdCasoDeUso,
        ILogger<ZonaUsuarioControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _obtenerZonaPorIdCasoDeUso = obtenerZonaPorIdCasoDeUso;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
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
        catch (EntidadNoEncontradaException ex)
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
