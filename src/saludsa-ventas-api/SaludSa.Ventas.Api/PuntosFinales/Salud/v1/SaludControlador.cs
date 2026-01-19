using Microsoft.AspNetCore.Mvc;

namespace SaludSa.Ventas.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador para health checks
/// </summary>
[ApiController]
[Route("api/salud/v1")]
public class SaludControlador : ControllerBase
{
    public SaludControlador()
    {
    }

    /// <summary>
    /// Health check del servicio (Liveness probe)
    /// Verifica que el proceso esté vivo
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        
        return Ok(new
        {
            servicio = "SaludSa.Ventas.Api",
            estado = "saludable",
            fecha = DateTime.UtcNow,
            version = "1.0.0"
        });
    }
}

