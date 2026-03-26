using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Catalogos.Api.PuntosFinales.Salud.v1;

/// <summary>
/// Controlador para readiness check (Readiness probe)
/// Verifica que el servicio esté listo para recibir tráfico
/// </summary>
[ApiController]
[Route("api/salud/v1")]
public class SaludReadinessControlador : ControllerBase
{
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IServicioEstadoPrecarga _precargaEstado;

    public SaludReadinessControlador(
        ILoggerPort loggerEventGrid,
        IServicioEstadoPrecarga precargaEstado)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _precargaEstado = precargaEstado;
    }

    /// <summary>
    /// Readiness check del servicio (Readiness probe)
    /// Verifica que el servicio esté listo para recibir tráfico (estado de precarga desde Redis cuando aplica).
    /// Retorna 200 solo si la precarga ya se completó; 503 si Redis no responde (timeout 3 s).
    /// Endpoint infraestructural para Kubernetes/Azure - No visible en Swagger
    /// </summary>
    [HttpGet("ready")]
    [ApiExplorerSettings(IgnoreApi = true)]  // Oculto de Swagger - solo para K8s/Azure
    [ProducesResponseType(typeof(object), 200)]
    [ProducesResponseType(typeof(object), 503)]
    public async Task<IActionResult> VerificarReadiness(CancellationToken cancellationToken = default)
    {
        const int timeoutReadinessMs = 3000;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(timeoutReadinessMs);

        try
        {
            var (listo, fechaPrecarga) = await _precargaEstado.ObtenerEstadoParaReadinessAsync(cts.Token).ConfigureAwait(false);

            if (!listo)
            {
                _loggerEventGrid.Warning("Readiness check FALLO - Precarga aun no completada", new Dictionary<string, string>());

                return StatusCode(503, new
                {
                    servicio = "SaludSa.Catalogos.Api",
                    listo = false,
                    mensaje = "Precarga en progreso. El servicio aun no esta listo para recibir trafico.",
                    fecha = DateTime.UtcNow
                });
            }

            _loggerEventGrid.Info("Readiness check OK - Servicio listo", new Dictionary<string, string>());

            return Ok(new
            {
                servicio = "SaludSa.Catalogos.Api",
                listo = true,
                fechaPrecarga,
                fecha = DateTime.UtcNow
            });
        }
        catch (OperationCanceledException)
        {
            _loggerEventGrid.Warning("Readiness check FALLO - Timeout leyendo estado de precarga (Redis)", new Dictionary<string, string>());
            return StatusCode(503, new
            {
                servicio = "SaludSa.Catalogos.Api",
                listo = false,
                mensaje = "Timeout al verificar estado de precarga.",
                fecha = DateTime.UtcNow
            });
        }
    }
}
