using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Logging.Abstractions;
using System.Reflection;

namespace SaludSa.Catalogos.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador para health checks
/// </summary>
[ApiController]
[Route("api/salud/v1")]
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

    /// <summary>
    /// Health check del servicio
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(object), 200)]
    public IActionResult VerificarSalud()
    {
        _logger.LogInformation("Health check ejecutado");

        _loggerEventGrid.Info("Health check ejecutado", new Dictionary<string, string>
        {
            { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
            { "Endpoint", HttpContext.Request.Path.Value ?? "" }
        });

        return Ok(new
        {
            servicio = "SaludSa.Catalogos.Api",
            estado = "saludable",
            fecha = DateTime.UtcNow,
            version = "1.0.0"
        });
    }
}


