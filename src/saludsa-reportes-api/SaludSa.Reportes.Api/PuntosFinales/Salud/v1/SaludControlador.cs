using Microsoft.AspNetCore.Mvc;
using Reportes.Aplicacion.DTOs;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador de health check para el servicio de Reportes
/// </summary>
[ApiController]
[Route("api/reportes/v1")]
[Produces("application/json")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public SaludControlador(
        ILogger<SaludControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Endpoint de salud para verificar que el servicio está funcionando
    /// </summary>
    [HttpGet("salud")]
    [ProducesResponseType(typeof(RespuestaExitosaDto), StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        _logger.LogInformation("Verificando salud del servicio de reportes");
        
        _loggerEventGrid.Info("Health check ejecutado", new Dictionary<string, string>
        {
            { "Servicio", "SaludSa.Reportes.Api" },
            { "Endpoint", "/api/reportes/v1/salud" }
        });
        
        return Ok(new RespuestaExitosaDto(
            Mensaje: "API de Reportes SaludSa funcionando correctamente",
            Datos: new
            {
                Timestamp = DateTime.Now,
                Version = "1.0.0",
                Servicio = "Reportes.Api"
            }
        ));
    }
}
