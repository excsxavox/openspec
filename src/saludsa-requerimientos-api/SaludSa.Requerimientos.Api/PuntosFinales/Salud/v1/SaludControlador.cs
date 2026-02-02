using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Requerimientos.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador de health check para el servicio de Requerimientos
/// </summary>
[ApiController]
[Route("api/requerimientos/v1")]
[Produces("application/json")]
public class SaludControlador : ControllerBase
{
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del controlador de salud
    /// </summary>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public SaludControlador(ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Endpoint de salud para verificar que el servicio está funcionando correctamente.
    /// </summary>
    /// <remarks>
    /// Este endpoint permite verificar el estado del microservicio de Requerimientos.
    /// No requiere autenticación y puede ser usado por sistemas de monitoreo y health checks.
    /// </remarks>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "API Requerimientos SaludSa funcionando correctamente"
    /// - data: Objeto con información del estado del servicio
    /// - errors: null
    /// </returns>
    /// <response code="200">Servicio funcionando correctamente. Retorna RespuestaApi con mensaje de confirmación del estado del servicio.</response>
    [HttpGet("salud")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        return this.HealthCheck(
            _loggerEventGrid,
            "API Requerimientos SaludSa funcionando correctamente");
    }
}
