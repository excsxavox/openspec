using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para la gestión de estados de ventas
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasEstadoControlador : ControllerBase
{
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ICambiarEstadoVentaCasoDeUso _cambiarEstadoCasoDeUso;
    private readonly IConsultarVentasPendientesCasoDeUso _consultarPendientesCasoDeUso;
    private readonly IReabrirVentaPendienteCasoDeUso _reabrirVentaCasoDeUso;
    private readonly IConsultarVentasRealizadasCasoDeUso _consultarRealizadasCasoDeUso;

    public VentasEstadoControlador(
        ILoggerPort loggerEventGrid,
        ICambiarEstadoVentaCasoDeUso cambiarEstadoCasoDeUso,
        IConsultarVentasPendientesCasoDeUso consultarPendientesCasoDeUso,
        IReabrirVentaPendienteCasoDeUso reabrirVentaCasoDeUso,
        IConsultarVentasRealizadasCasoDeUso consultarRealizadasCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _cambiarEstadoCasoDeUso = cambiarEstadoCasoDeUso ?? throw new ArgumentNullException(nameof(cambiarEstadoCasoDeUso));
        _consultarPendientesCasoDeUso = consultarPendientesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarPendientesCasoDeUso));
        _reabrirVentaCasoDeUso = reabrirVentaCasoDeUso ?? throw new ArgumentNullException(nameof(reabrirVentaCasoDeUso));
        _consultarRealizadasCasoDeUso = consultarRealizadasCasoDeUso ?? throw new ArgumentNullException(nameof(consultarRealizadasCasoDeUso));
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
