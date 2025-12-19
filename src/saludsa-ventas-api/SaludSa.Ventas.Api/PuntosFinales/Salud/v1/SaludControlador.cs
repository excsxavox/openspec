using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Ventas.Api.PuntosFinales.Salud.v1;

[ApiController]
[Route("api/v1/[controller]")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;

    public SaludControlador(ILogger<SaludControlador> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Endpoint de health check
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        _logger.LogInformation("Health check ejecutado en Ventas API");
        return Ok(Resultado<string>.Exito("Servicio de Ventas funcionando correctamente"));
    }
}

