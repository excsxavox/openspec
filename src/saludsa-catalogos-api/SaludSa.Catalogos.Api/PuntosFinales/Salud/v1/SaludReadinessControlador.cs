using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Api.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Catalogos.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador para readiness check (Readiness probe)
/// Verifica que el servicio esté listo para recibir tráfico
/// </summary>
[ApiController]
[Route("api/salud/v1")]
public class SaludReadinessControlador : ControllerBase
{
    private readonly ILogger<SaludReadinessControlador> _logger;
    private readonly IServicioEstadoPrecarga _precargaEstado;

    public SaludReadinessControlador(
        ILogger<SaludReadinessControlador> logger,
        IServicioEstadoPrecarga precargaEstado)
    {
        _logger = logger;
        _precargaEstado = precargaEstado;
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
