using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Seguridad.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador de health check para el servicio de Seguridad
/// </summary>
[ApiController]
[Route("api/seguridad/v1")]
[Produces("application/json")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;

    public SaludControlador(
        ILogger<SaludControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
    {
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
    }

    /// <summary>
    /// Endpoint de salud para verificar que el servicio está funcionando
    /// </summary>
    [HttpGet("salud")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        _logger.LogInformation("Verificando salud del servicio de seguridad");
        
        var servicioNombre = Assembly.GetEntryAssembly()?.GetName().Name ?? "Desconocido";
        var endpoint = HttpContext.Request.Path.Value ?? "/";

        _loggerEventGrid.Info("Health check ejecutado", new Dictionary<string, string>
        {
            { "Servicio", servicioNombre },
            { "Endpoint", endpoint }
        });

        return Ok(new
        {
            mensaje = "API Seguridad SaludSa funcionando correctamente",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = servicioNombre,
            estado = "saludable"
        });
    }
}
