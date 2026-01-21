using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Requerimientos.Api.PuntosFinales.Salud.v1;

[ApiController]
[Route("api/requerimientos/v1")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public SaludControlador(
        ILogger<SaludControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
    }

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
            mensaje = "API Requerimientos SaludSa funcionando correctamente",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = servicioNombre
        });
    }
}
