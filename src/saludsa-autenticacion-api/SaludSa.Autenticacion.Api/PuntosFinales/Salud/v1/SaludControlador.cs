using Microsoft.AspNetCore.Mvc;

namespace Autenticacion.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador de health check para el servicio de Autenticación
/// </summary>
[ApiController]
[Route("api/autenticacion/v1")]
[Produces("application/json")]
public class SaludControlador : ControllerBase
{
    /// <summary>
    /// Endpoint de salud para verificar que el servicio está funcionando
    /// </summary>
    [HttpGet("salud")]
    public IActionResult VerificarSalud()
    {
        return Ok(new 
        { 
            mensaje = "Servicio de Autenticación funcionando correctamente", 
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = "Autenticacion.Api"
        });
    }
}
