using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Logging.Abstractions;

namespace Usuarios.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador de health check para el servicio de Usuarios
/// </summary>
[ApiController]
[Route("api/usuarios/v1")]
[Produces("application/json")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del controlador de salud
    /// </summary>
    /// <param name="logger">Logger estándar</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public SaludControlador(
        ILogger<SaludControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Endpoint de salud para verificar que el servicio está funcionando
    /// </summary>
    [HttpGet("salud")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        _logger.LogInformation("Verificando salud del servicio de usuarios");
        
        var servicioNombre = Assembly.GetEntryAssembly()?.GetName().Name ?? "Desconocido";
        var endpoint = HttpContext.Request.Path.Value ?? "/";

        _loggerEventGrid.Info("Health check ejecutado", new Dictionary<string, string>
        {
            { "Servicio", servicioNombre },
            { "Endpoint", endpoint }
        });

        return Ok(new 
        { 
            mensaje = "Servicio de Usuarios funcionando correctamente", 
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = servicioNombre
        });
    }
}
