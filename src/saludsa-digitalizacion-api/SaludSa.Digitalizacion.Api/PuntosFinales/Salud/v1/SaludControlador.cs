using Microsoft.AspNetCore.Mvc;

namespace SaludSa.Digitalizacion.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador para verificación de salud del servicio
/// </summary>
[ApiController]
[Route("api/digitalizacion/v1")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;

    /// <summary>
    /// Constructor del controlador de salud
    /// </summary>
    public SaludControlador(ILogger<SaludControlador> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Verifica el estado de salud del servicio
    /// </summary>
    /// <returns>Información del estado del servicio</returns>
    [HttpGet("salud")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        return Ok(new
        {
            mensaje = "API Digitalizacion SaludSa funcionando correctamente",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = "SaludSa.Digitalizacion.Api"
        });
    }
}
