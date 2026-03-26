using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Logging.Abstractions;

namespace Autenticacion.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador de health check para el servicio de Autenticación
/// </summary>
[ApiController]
[Route("api/autenticacion/v1")]
[Produces("application/json")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del controlador de salud
    /// </summary>
    /// <param name="logger">Logger para registro de eventos</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public SaludControlador(
        ILogger<SaludControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Verifica el estado de salud del microservicio de Autenticación.
    /// </summary>
    /// <remarks>
    /// Este endpoint permite verificar el estado del microservicio de Autenticación.
    /// No requiere autenticación y puede ser usado por sistemas de monitoreo y health checks.
    /// </remarks>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - mensaje: "Servicio de Autenticación funcionando correctamente"
    /// - timestamp: Fecha y hora UTC de la verificación
    /// - version: Versión del servicio (ej: "1.0.0")
    /// - servicio: Nombre del servicio
    /// </returns>
    /// <response code="200">Servicio funcionando correctamente. Retorna objeto con información del estado del servicio.</response>
    [HttpGet("salud")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult VerificarSalud()
    {
        _logger.LogInformation("Verificando salud del servicio de autenticación");
        
        var servicioNombre = Assembly.GetEntryAssembly()?.GetName().Name ?? "Desconocido";
        var endpoint = HttpContext.Request.Path.Value ?? "/";

        _loggerEventGrid.Info("Health check ejecutado", new Dictionary<string, string>
        {
            { "Servicio", servicioNombre },
            { "Endpoint", endpoint }
        });

        return Ok(new 
        { 
            mensaje = "Servicio de Autenticación funcionando correctamente", 
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = servicioNombre
        });
    }
}
