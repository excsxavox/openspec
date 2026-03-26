using Microsoft.AspNetCore.Mvc;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para reabrir ventas pendientes
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasReabrirControlador : ControllerBase
{
    private readonly IReabrirVentaPendienteCasoDeUso _reabrirVentaCasoDeUso;

    public VentasReabrirControlador(IReabrirVentaPendienteCasoDeUso reabrirVentaCasoDeUso)
    {
        _reabrirVentaCasoDeUso = reabrirVentaCasoDeUso ?? throw new ArgumentNullException(nameof(reabrirVentaCasoDeUso));
    }

    /// <summary>
    /// Reabre una venta pendiente que fue cerrada
    /// </summary>
    [HttpPut("{ventaId}/reabrir")]
    [ProducesResponseType(typeof(ReabrirVentaPendienteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reabrir(
        Guid ventaId,
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        var request = new ReabrirVentaPendienteRequest
        {
            VentaId = ventaId,
            UsuarioId = usuarioId
        };

        var resultado = await _reabrirVentaCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            return BadRequest(new { errores = resultado.Errores });
        }

        return Ok(resultado.Valor);
    }
}
