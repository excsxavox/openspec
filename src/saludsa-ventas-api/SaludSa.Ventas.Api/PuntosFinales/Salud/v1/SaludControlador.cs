using Microsoft.AspNetCore.Mvc;

namespace SaludSa.Ventas.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador para health checks
/// </summary>
[ApiController]
[Route("api/salud/v1")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;

    public SaludControlador(ILogger<SaludControlador> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Health check del servicio (Liveness probe)
    /// Verifica que el proceso esté vivo
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        _logger.LogInformation("Health check ejecutado en Ventas API");
        
        return Ok(new
        {
            servicio = "SaludSa.Ventas.Api",
            estado = "saludable",
            fecha = DateTime.UtcNow,
            version = "1.0.0"
        });
    }
}

