using Microsoft.AspNetCore.Mvc;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para cambiar el estado de ventas
/// </summary>
[ApiController]
[Route("api/ventas/v1/ventas")]
[Produces("application/json")]
public class VentasCambiarEstadoControlador : ControllerBase
{
    private readonly ICambiarEstadoVentaCasoDeUso _cambiarEstadoCasoDeUso;

    public VentasCambiarEstadoControlador(ICambiarEstadoVentaCasoDeUso cambiarEstadoCasoDeUso)
    {
        _cambiarEstadoCasoDeUso = cambiarEstadoCasoDeUso ?? throw new ArgumentNullException(nameof(cambiarEstadoCasoDeUso));
    }

    /// <summary>
    /// Cambia el estado de una venta
    /// Estados válidos: 0=Eliminada, 1=Pendiente, 2=EnProceso, 3=Aprobada, 4=Rechazada, 5=Completada, 6=Cancelada
    /// </summary>
    [HttpPut("{ventaId}/estado")]
    [ProducesResponseType(typeof(CambiarEstadoVentaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(
        Guid ventaId,
        [FromBody] CambiarEstadoVentaRequest request,
        CancellationToken cancellationToken)
    {
        if (request.VentaId != ventaId)
        {
            return BadRequest(new
            {
                error = "El VentaId del body no coincide con el de la ruta",
                ventaIdRuta = ventaId,
                ventaIdBody = request.VentaId
            });
        }

        var resultado = await _cambiarEstadoCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            return BadRequest(new { errores = resultado.Errores });
        }

        return Ok(resultado.Valor);
    }
}
