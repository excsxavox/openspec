using Microsoft.AspNetCore.Mvc;

namespace SaludSa.Perfil.Api.PuntosFinales.Salud.v1;

[ApiController]
[Route("api/perfil/v1")]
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
            mensaje = "API Perfil SaludSa funcionando correctamente",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = "SaludSa.Perfil.Api"
        });
    }
}
