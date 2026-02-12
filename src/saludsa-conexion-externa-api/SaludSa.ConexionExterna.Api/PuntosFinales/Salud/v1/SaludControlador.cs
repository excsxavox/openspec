using Microsoft.AspNetCore.Mvc;

namespace SaludSa.ConexionExterna.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador de health check para el servicio Conexión Externa.
/// </summary>
[ApiController]
[Route("api/conexion-externa/v1")]
[Produces("application/json")]
public class SaludControlador : ControllerBase
{
    /// <summary>
    /// Verifica que el servicio esté operativo.
    /// </summary>
    [HttpGet("salud")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        return Ok(new
        {
            Estado = "Saludable",
            Servicio = "SaludSa.ConexionExterna.Api",
            Mensaje = "API Conexión Externa funcionando correctamente",
            Timestamp = DateTime.UtcNow,
            Version = "1.0.0"
        });
    }
}
