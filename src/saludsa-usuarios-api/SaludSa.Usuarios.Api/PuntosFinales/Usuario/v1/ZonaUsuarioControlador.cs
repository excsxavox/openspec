using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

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
    private readonly IObtenerZonaPorIdCasoDeUso _obtenerZonaPorIdCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del controlador de zonas de usuario
    /// </summary>
    /// <param name="obtenerZonaPorIdCasoDeUso">Caso de uso para obtener zona por ID</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones</param>
    public ZonaUsuarioControlador(
        IObtenerZonaPorIdCasoDeUso obtenerZonaPorIdCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _obtenerZonaPorIdCasoDeUso = obtenerZonaPorIdCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerZonaPorIdCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            var resultado = await _obtenerZonaPorIdCasoDeUso.EjecutarAsync(idZona, cancellationToken);
            return this.Ok(resultado, "Zona obtenida exitosamente");
        }
        catch (ArgumentException ex)
        {
            _loggerEventGrid.Error("Error de validación al obtener zona por ID", ex);
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadNoEncontradaException ex)
        {
            _loggerEventGrid.Error("Zona no encontrada", ex);
            return this.NotFound("Zona no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener zona por ID", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener la zona");
        }
    }
}
