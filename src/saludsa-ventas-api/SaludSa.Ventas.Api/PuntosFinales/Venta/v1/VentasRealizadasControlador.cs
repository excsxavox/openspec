using Microsoft.AspNetCore.Mvc;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar ventas realizadas (completadas)
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasRealizadasControlador : ControllerBase
{
    private readonly IConsultarVentasRealizadasCasoDeUso _consultarRealizadasCasoDeUso;

    public VentasRealizadasControlador(IConsultarVentasRealizadasCasoDeUso consultarRealizadasCasoDeUso)
    {
        _consultarRealizadasCasoDeUso = consultarRealizadasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarRealizadasCasoDeUso));
    }

    /// <summary>
    /// Consulta las ventas realizadas (completadas) de un usuario
    /// </summary>
    [HttpGet("realizadas")]
    [ProducesResponseType(typeof(ConsultarVentasRealizadasResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConsultarRealizadas(
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        var request = new ConsultarVentasRealizadasRequest
        {
            UsuarioId = usuarioId
        };

        var resultado = await _consultarRealizadasCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            return BadRequest(new { errores = resultado.Errores });
        }

        return Ok(resultado.Valor);
    }
}
