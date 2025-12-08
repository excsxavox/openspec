using Microsoft.AspNetCore.Mvc;

namespace Usuarios.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador de health check para el servicio de Usuarios
/// </summary>
[ApiController]
[Route("api/usuarios/v1")]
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
            mensaje = "Servicio de Usuarios funcionando correctamente", 
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = "Usuarios.Api"
        });
    }
}
