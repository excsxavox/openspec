using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Api.Servicios;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Reflection;

namespace SaludSa.Catalogos.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador para health check (Liveness probe)
/// Verifica que el proceso esté vivo
/// </summary>
[ApiController]
[Route("api/salud/v1")]
public class SaludLivenessControlador : ControllerBase
{
    private readonly ILogger<SaludLivenessControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IProveedorIdTrace _proveedorIdTrace;

    public SaludLivenessControlador(
        ILogger<SaludLivenessControlador> logger,
        ILoggerPort loggerEventGrid,
        IProveedorIdTrace proveedorIdTrace)
    {
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _proveedorIdTrace = proveedorIdTrace;
    }

    /// <summary>
    /// Health check del servicio (Liveness probe)
    /// Verifica que el proceso esté vivo
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(object), 200)]
    public IActionResult VerificarSalud()
    {
        _logger.LogInformation("Health check ejecutado");

        _loggerEventGrid.Info("Health check ejecutado", new Dictionary<string, string>
        {
            { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
            { "Endpoint", _proveedorIdTrace.ObtenerRutaActual() }
        });

        return Ok(new
        {
            servicio = "SaludSa.Catalogos.Api",
            estado = "saludable",
            fecha = DateTime.UtcNow,
            version = "1.0.0"
        });
    }
}
