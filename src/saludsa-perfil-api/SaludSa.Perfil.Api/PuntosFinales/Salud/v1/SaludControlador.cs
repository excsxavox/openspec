using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Perfil.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador para verificar el estado de salud del microservicio
/// </summary>
[ApiController]
[Route("api/perfil/v1")]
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
    /// Verifica el estado de salud del microservicio
    /// </summary>
    /// <returns>Información del estado del servicio</returns>
    [HttpGet("salud")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        _logger.LogInformation("Endpoint /salud llamado");
        
        var servicioNombre = Assembly.GetEntryAssembly()?.GetName().Name ?? "Desconocido";
        var endpoint = HttpContext.Request.Path.Value ?? "/";

        _loggerEventGrid.Info("Health check ejecutado", new Dictionary<string, string>
        {
            { "Servicio", servicioNombre },
            { "Endpoint", endpoint }
        });

        return Ok(new
        {
            mensaje = "API Perfil SaludSa funcionando correctamente",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = servicioNombre
        });
    }
}
