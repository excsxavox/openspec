using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Requerimientos.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador de health check para el servicio de Requerimientos
/// </summary>
[ApiController]
[Route("api/requerimientos/v1")]
[Produces("application/json")]
public class SaludControlador : ControllerBase
{
    private readonly ILoggerPort _loggerEventGrid;

    public SaludControlador(ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Endpoint de salud para verificar que el servicio está funcionando
    /// </summary>
    [HttpGet("salud")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        return this.HealthCheck(
            _loggerEventGrid,
            "API Requerimientos SaludSa funcionando correctamente");
    }
}
