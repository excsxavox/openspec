using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Perfil.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador para verificar el estado de salud del microservicio
/// </summary>
[ApiController]
[Route("api/perfil/v1")]
public class SaludControlador : ControllerBase
{
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del controlador de salud
    /// </summary>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public SaludControlador(
        ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Verifica el estado de salud del microservicio de Perfil.
    /// </summary>
    /// <remarks>
    /// Este endpoint permite verificar el estado del microservicio de Perfil.
    /// No requiere autenticación y puede ser usado por sistemas de monitoreo y health checks.
    /// </remarks>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - mensaje: "API Perfil SaludSa funcionando correctamente"
    /// - timestamp: Fecha y hora UTC de la verificación
    /// - version: Versión del servicio (ej: "1.0.0")
    /// - servicio: Nombre del servicio
    /// </returns>
    /// <response code="200">Servicio funcionando correctamente. Retorna objeto con información del estado del servicio.</response>
    [HttpGet("salud")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        var servicioNombre = Assembly.GetEntryAssembly()?.GetName().Name ?? "Desconocido";

        return Ok(new
        {
            mensaje = "API Perfil SaludSa funcionando correctamente",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = servicioNombre
        });
    }
}
