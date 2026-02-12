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
/// Controlador para obtener lugares por ID bajo la ruta /api/usuarios/v1/lugar
/// </summary>
[ApiController]
[Route("api/usuarios/v1/lugar")]
[Produces("application/json")]
[Authorize]
public class LugarUsuarioControlador : ControllerBase
{
    private readonly ObtenerLugarPorIdCasoDeUso _obtenerLugarPorIdCasoDeUso;
    private readonly ILogger<LugarUsuarioControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del controlador de lugares de usuario
    /// </summary>
    /// <param name="obtenerLugarPorIdCasoDeUso">Caso de uso para obtener lugar por ID</param>
    /// <param name="logger">Logger estándar</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public LugarUsuarioControlador(
        ObtenerLugarPorIdCasoDeUso obtenerLugarPorIdCasoDeUso,
        ILogger<LugarUsuarioControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _obtenerLugarPorIdCasoDeUso = obtenerLugarPorIdCasoDeUso;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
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
