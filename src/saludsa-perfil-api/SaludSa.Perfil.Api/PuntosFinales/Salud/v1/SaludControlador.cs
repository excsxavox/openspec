using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Perfil.Api.PuntosFinales.Salud.v1;

[ApiController]
[Route("api/perfil/v1")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;

    public SaludControlador(
        ILogger<SaludControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
    {
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
    }

    [HttpGet("salud")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult VerificarSalud()
    {
        _logger.LogInformation("Endpoint /salud llamado");
        
        _loggerEventGrid.Info("Health check ejecutado", new Dictionary<string, string>
        {
            { "Servicio", "SaludSa.Perfil.Api" },
            { "Endpoint", "/api/perfil/v1/salud" }
        });

        return Ok(new
        {
            mensaje = "API Perfil SaludSa funcionando correctamente",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            servicio = "SaludSa.Perfil.Api"
        });
    }
}
