using Microsoft.AspNetCore.Mvc;

namespace SaludSa.ConexionExterna.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Respuesta del endpoint de salud.
/// </summary>
internal record SaludRespuesta(string Estado, string Servicio, string Mensaje, DateTime Timestamp, string Version);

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
    [ProducesResponseType(typeof(SaludRespuesta), StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        return Ok(new SaludRespuesta(
            Estado: "Saludable",
            Servicio: "SaludSa.ConexionExterna.Api",
            Mensaje: "API Conexión Externa funcionando correctamente",
            Timestamp: DateTime.UtcNow,
            Version: "1.0.0"));
    }
}
