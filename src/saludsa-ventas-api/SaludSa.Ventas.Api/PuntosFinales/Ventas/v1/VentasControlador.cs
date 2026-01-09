using Microsoft.AspNetCore.Mvc;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Api.PuntosFinales.Ventas.v1;

/// <summary>
/// Controlador para la gestión de ventas
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasControlador : ControllerBase
{
    private readonly ILogger<VentasControlador> _logger;
    private readonly ICambiarEstadoVentaCasoDeUso _cambiarEstadoCasoDeUso;
    private readonly IConsultarVentasPendientesCasoDeUso _consultarPendientesCasoDeUso;
    private readonly IReabrirVentaPendienteCasoDeUso _reabrirVentaCasoDeUso;
    private readonly IConsultarVentasRealizadasCasoDeUso _consultarRealizadasCasoDeUso;

    public VentasControlador(
        ILogger<VentasControlador> logger,
        ICambiarEstadoVentaCasoDeUso cambiarEstadoCasoDeUso,
        IConsultarVentasPendientesCasoDeUso consultarPendientesCasoDeUso,
        IReabrirVentaPendienteCasoDeUso reabrirVentaCasoDeUso,
        IConsultarVentasRealizadasCasoDeUso consultarRealizadasCasoDeUso)
    {
        _logger = logger;
        _cambiarEstadoCasoDeUso = cambiarEstadoCasoDeUso;
        _consultarPendientesCasoDeUso = consultarPendientesCasoDeUso;
        _reabrirVentaCasoDeUso = reabrirVentaCasoDeUso;
        _consultarRealizadasCasoDeUso = consultarRealizadasCasoDeUso;
    }

    /// <summary>
    /// Cambia el estado de una venta
    /// Estados válidos: 0=Eliminada, 1=Pendiente, 2=EnProceso, 3=Aprobada, 4=Rechazada, 5=Completada, 6=Cancelada
    /// </summary>
    /// <param name="ventaId">ID de la venta</param>
    /// <param name="request">Datos para cambiar el estado</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con el nuevo estado de la venta</returns>
    [HttpPut("{ventaId}/estado")]
    [ProducesResponseType(typeof(CambiarEstadoVentaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(
        int ventaId,
        [FromBody] CambiarEstadoVentaRequest request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Cambio de estado solicitado para VentaId {VentaId} a {Estado} por Usuario {UsuarioId}",
            ventaId,
            request.NuevoEstado,
            request.UsuarioId);

        // Validar que el VentaId del request coincida con el de la ruta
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
            _logger.LogWarning(
                "Error al cambiar estado de venta {VentaId}: {Errores}",
                ventaId,
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation(
            "Estado de venta {VentaId} cambiado exitosamente a {Estado}",
            ventaId,
            resultado.Valor?.EstadoActual);

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Consulta las ventas pendientes de un usuario
    /// </summary>
    /// <param name="usuarioId">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas pendientes</returns>
    [HttpGet("pendientes")]
    [ProducesResponseType(typeof(ConsultarVentasPendientesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConsultarPendientes(
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Consultando ventas pendientes para usuario {UsuarioId}", usuarioId);

        var request = new ConsultarVentasPendientesRequest
        {
            UsuarioId = usuarioId
        };

        var resultado = await _consultarPendientesCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            _logger.LogWarning(
                "Error al consultar ventas pendientes para usuario {UsuarioId}: {Errores}",
                usuarioId,
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation(
            "Se encontraron {Cantidad} ventas pendientes para usuario {UsuarioId}",
            resultado.Valor?.Ventas?.Count ?? 0,
            usuarioId);

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Reabre una venta pendiente que fue cerrada
    /// </summary>
    /// <param name="ventaId">ID de la venta a reabrir</param>
    /// <param name="usuarioId">ID del usuario que realiza la acción</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado de la operación</returns>
    [HttpPut("{ventaId}/reabrir")]
    [ProducesResponseType(typeof(ReabrirVentaPendienteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reabrir(
        int ventaId,
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Reapertura de venta {VentaId} solicitada por usuario {UsuarioId}",
            ventaId,
            usuarioId);

        var request = new ReabrirVentaPendienteRequest
        {
            VentaId = ventaId,
            UsuarioId = usuarioId
        };

        var resultado = await _reabrirVentaCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            _logger.LogWarning(
                "Error al reabrir venta {VentaId}: {Errores}",
                ventaId,
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation("Venta {VentaId} reabierta exitosamente", ventaId);

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Consulta las ventas realizadas (completadas) de un usuario
    /// </summary>
    /// <param name="usuarioId">ID del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas realizadas</returns>
    [HttpGet("realizadas")]
    [ProducesResponseType(typeof(ConsultarVentasRealizadasResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConsultarRealizadas(
        [FromQuery] int usuarioId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Consultando ventas realizadas para usuario {UsuarioId}", usuarioId);

        var request = new ConsultarVentasRealizadasRequest
        {
            UsuarioId = usuarioId
        };

        var resultado = await _consultarRealizadasCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            _logger.LogWarning(
                "Error al consultar ventas realizadas para usuario {UsuarioId}: {Errores}",
                usuarioId,
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation(
            "Se encontraron {Cantidad} ventas realizadas para usuario {UsuarioId}",
            resultado.Valor?.Ventas?.Count ?? 0,
            usuarioId);

        return Ok(resultado.Valor);
    }
}
