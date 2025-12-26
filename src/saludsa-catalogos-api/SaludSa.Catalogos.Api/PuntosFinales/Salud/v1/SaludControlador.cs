using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Api.Servicios;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;
using SaludSa.Compartido.Logging.Abstractions;
using System.Reflection;

namespace SaludSa.Catalogos.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador para health checks
/// </summary>
[ApiController]
[Route("api/salud/v1")]
public class SaludControlador : ControllerBase
{
    private readonly ILogger<SaludControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IServicioEstadoPrecarga _precargaEstado;
    private readonly IProveedorIdTrace _proveedorIdTrace;

    public SaludControlador(
        ILogger<SaludControlador> logger,
        ILoggerPort loggerEventGrid,
        IServicioEstadoPrecarga precargaEstado,
        IProveedorIdTrace proveedorIdTrace)
    {
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _precargaEstado = precargaEstado;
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

    /// <summary>
    /// Readiness check del servicio (Readiness probe)
    /// Verifica que el servicio esté listo para recibir tráfico
    /// Retorna 200 solo si la precarga inicial ya se completó
    /// Endpoint infraestructural para Kubernetes/Azure - No visible en Swagger
    /// </summary>
    [HttpGet("ready")]
    [ApiExplorerSettings(IgnoreApi = true)]  // Oculto de Swagger - solo para K8s/Azure
    [ProducesResponseType(typeof(object), 200)]
    [ProducesResponseType(typeof(object), 503)]
    public IActionResult VerificarReadiness()
    {
        if (!_precargaEstado.PrecargaCompletada)
        {
            _logger.LogWarning("Readiness check FALLO - Precarga aun no completada");
            
            return StatusCode(503, new
            {
                servicio = "SaludSa.Catalogos.Api",
                listo = false,
                mensaje = "Precarga en progreso. El servicio aun no esta listo para recibir trafico.",
                fecha = DateTime.UtcNow
            });
        }

        _logger.LogDebug("Readiness check OK - Servicio listo");

        return Ok(new
        {
            servicio = "SaludSa.Catalogos.Api",
            listo = true,
            fechaPrecarga = _precargaEstado.FechaPrecarga,
            fecha = DateTime.UtcNow
        });
    }
}


