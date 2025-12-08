using Microsoft.AspNetCore.Mvc;

namespace SaludSa.Menu.Api.PuntosFinales.Salud.v1;

[ApiController]
[Route("api/menu/v1")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;

    public SaludControlador(ILogger<SaludControlador> logger)
    {
        _logger = logger;
    }

    [HttpGet("salud")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        return Ok(new
        {
            mensaje = "API Menu SaludSa funcionando correctamente",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = "SaludSa.Menu.Api"
        });
    }
}
