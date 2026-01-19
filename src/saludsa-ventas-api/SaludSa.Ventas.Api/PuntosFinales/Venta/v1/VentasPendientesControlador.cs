using Microsoft.AspNetCore.Mvc;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar ventas pendientes
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasPendientesControlador : ControllerBase
{
    private readonly IConsultarVentasPendientesCasoDeUso _consultarPendientesCasoDeUso;

    public VentasPendientesControlador(IConsultarVentasPendientesCasoDeUso consultarPendientesCasoDeUso)
    {
        _consultarPendientesCasoDeUso = consultarPendientesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarPendientesCasoDeUso));
    }

    /// <summary>
    /// Consulta las ventas pendientes de un usuario
    /// </summary>
    [HttpGet("pendientes")]
    [ProducesResponseType(typeof(ConsultarVentasPendientesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConsultarPendientes(
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        var request = new ConsultarVentasPendientesRequest
        {
            UsuarioId = usuarioId
        };

        var resultado = await _consultarPendientesCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            return BadRequest(new { errores = resultado.Errores });
        }

        return Ok(resultado.Valor);
    }
}
