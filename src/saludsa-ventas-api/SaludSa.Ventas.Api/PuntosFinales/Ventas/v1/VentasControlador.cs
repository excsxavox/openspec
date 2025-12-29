using Microsoft.AspNetCore.Mvc;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Api.PuntosFinales.Ventas.v1;

/// <summary>
/// Controlador para la gestión de estados de una venta
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
public class VentasControlador : ControllerBase
{
    private readonly ILogger<VentasControlador> _logger;
    private readonly ICambiarEstadoVentaCasoDeUso _casoDeUso;
    private readonly IConsultarVentasPendientesCasoDeUso _consultar;
    private readonly IReabrirVentaPendienteCasoDeUso _reabrir;
    private readonly IConsultarVentasRealizadasCasoDeUso _vRealizadaCasoDeUso;

    public VentasControlador(
        ILogger<VentasControlador> logger, ICambiarEstadoVentaCasoDeUso casoDeUso,
        IConsultarVentasPendientesCasoDeUso consultar,
        IReabrirVentaPendienteCasoDeUso reabrir,
        IConsultarVentasRealizadasCasoDeUso vRealizadaCasoDeUso)
    {
        _logger = logger;
        _casoDeUso = casoDeUso;
        _consultar = consultar;
        _reabrir = reabrir;
        _vRealizadaCasoDeUso = vRealizadaCasoDeUso;
    }

    /// <summary>
    /// Cambia el estado de aceptación de una venta
    /// </summary>
    [HttpPut("{ventaId}/estado")]
    [ProducesResponseType(typeof(CambiarEstadoVentaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(
        //int ventaId,
        [FromBody] CambiarEstadoVentaRequest request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Cambio de estado solicitado para VentaId {VentaId} a {Estado}",
            request.VentaId,
            request.NuevoEstado);

        //var comando = request with { VentaId = ventaId };

        var resultado = await _casoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
            return BadRequest(resultado.Errores);

        return Ok(resultado.Valor);
    }

    [HttpGet("{ventaId}/consultar")]
    public async Task<IActionResult> Consultar(
    [FromQuery] int usuarioId,
    CancellationToken ct)
    {
        var request = new ConsultarVentasPendientesRequest
        {
            UsuarioId = usuarioId
        };

        var resultado = await _consultar.EjecutarAsync(request, ct);

        return Ok(resultado.Valor);
    }

    [HttpPut("{ventaId}/reabrir")]
    public async Task<IActionResult> Reabrir(
    int ventaId,
    [FromQuery] int usuarioId,
    CancellationToken ct)
    {
        var request = new ReabrirVentaPendienteRequest
        {
            VentaId = ventaId,
            UsuarioId = usuarioId
        };

        var resultado = await _reabrir.EjecutarAsync(request, ct);

        return Ok(resultado.Valor);
    }

    [HttpGet("realizadas")]
    [ProducesResponseType(typeof(ConsultarVentasRealizadasResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarVentaRealizada(
    [FromQuery] int usuarioId,
    CancellationToken ct)
    {
        var resultado = await _vRealizadaCasoDeUso.EjecutarAsync(
            new ConsultarVentasRealizadasRequest
            {
                UsuarioId = usuarioId
            },
            ct);

        if (resultado.EsFallido)
            return BadRequest(resultado.Errores);

        return Ok(resultado.Valor);
    }
}
