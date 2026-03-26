using System.Reflection;
using Microsoft.AspNetCore.Mvc;

namespace SaludSa.Menu.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador para verificar el estado de salud del microservicio
/// </summary>
[ApiController]
[Route("api/menu/v1")]
public class SaludControlador : ControllerBase
{
    /// <summary>
    /// Constructor del controlador de salud
    /// </summary>
    public SaludControlador()
    {
    }

    /// <summary>
    /// Verifica el estado de salud del microservicio de Menú.
    /// </summary>
    /// <remarks>
    /// Este endpoint permite verificar el estado del microservicio de Menú.
    /// No requiere autenticación y puede ser usado por sistemas de monitoreo y health checks.
    /// </remarks>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - mensaje: "API Menu SaludSa funcionando correctamente"
    /// - timestamp: Fecha y hora UTC de la verificación
    /// - version: Versión del servicio (ej: "1.0.0")
    /// - servicio: Nombre del servicio
    /// </returns>
    /// <response code="200">Servicio funcionando correctamente. Retorna objeto con información del estado del servicio.</response>
    [HttpGet("salud")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult VerificarSalud()
    {
        var servicioNombre = Assembly.GetEntryAssembly()?.GetName().Name ?? "Desconocido";

        return Ok(new
        {
            mensaje = "API Menu SaludSa funcionando correctamente",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = servicioNombre
        });
    }
}
