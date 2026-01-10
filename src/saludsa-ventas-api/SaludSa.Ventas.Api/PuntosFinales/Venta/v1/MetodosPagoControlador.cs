using Microsoft.AspNetCore.Mvc;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para la gestión de métodos de pago
/// </summary>
[ApiController]
[Route("api/ventas/v1/metodos-pago")]
[Produces("application/json")]
public class MetodosPagoControlador : ControllerBase
{
    private readonly ILogger<MetodosPagoControlador> _logger;
    private readonly IConsultarMetodosPagoCasoDeUso _consultarCasoDeUso;
    private readonly IAgregarMetodoPagoCasoDeUso _agregarCasoDeUso;
    private readonly IActualizarMetodoPagoCasoDeUso _actualizarCasoDeUso;
    private readonly IEliminarMetodoPagoCasoDeUso _eliminarCasoDeUso;

    public MetodosPagoControlador(
        ILogger<MetodosPagoControlador> logger,
        IConsultarMetodosPagoCasoDeUso consultarCasoDeUso,
        IAgregarMetodoPagoCasoDeUso agregarCasoDeUso,
        IActualizarMetodoPagoCasoDeUso actualizarCasoDeUso,
        IEliminarMetodoPagoCasoDeUso eliminarCasoDeUso)
    {
        _logger = logger;
        _consultarCasoDeUso = consultarCasoDeUso;
        _agregarCasoDeUso = agregarCasoDeUso;
        _actualizarCasoDeUso = actualizarCasoDeUso;
        _eliminarCasoDeUso = eliminarCasoDeUso;
    }

    /// <summary>
    /// Obtener métodos de pago de una venta
    /// </summary>
    /// <param name="idVentas">ID de la venta</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de métodos de pago de la venta</returns>
    [HttpGet]
    [ProducesResponseType(typeof(ConsultarMetodosPagoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerMetodosPago(
        [FromQuery(Name = "idVentas")] int idVentas,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Consultando métodos de pago para venta {IdVentas}",
            idVentas);

        var request = new ConsultarMetodosPagoRequest
        {
            IdVentas = idVentas
        };

        var resultado = await _consultarCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            _logger.LogWarning(
                "Error al consultar métodos de pago para venta {IdVentas}: {Errores}",
                idVentas,
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation(
            "Se encontraron {Cantidad} métodos de pago para venta {IdVentas}",
            resultado.Valor?.MetodosPago?.Count ?? 0,
            idVentas);

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Agregar nuevo método de pago
    /// </summary>
    /// <param name="request">Datos del método de pago a agregar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Método de pago creado</returns>
    [HttpPost("agregar")]
    [ProducesResponseType(typeof(AgregarMetodoPagoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AgregarMetodoPago(
        [FromBody] AgregarMetodoPagoRequest request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Agregando nuevo método de pago para venta {IdVentas}",
            request.IdVentas);

        var resultado = await _agregarCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (resultado.EsFallido)
        {
            _logger.LogWarning(
                "Error al agregar método de pago: {Errores}",
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation(
            "Método de pago {MetodoPagoId} agregado exitosamente",
            resultado.Valor?.IdMetodosPago);

        return CreatedAtAction(
            nameof(ObtenerMetodosPago),
            new { idVentas = request.IdVentas },
            resultado.Valor);
    }

    /// <summary>
    /// Actualiza un método de pago existente
    /// </summary>
    /// <param name="idMetodosPago">ID del método de pago</param>
    /// <param name="request">Datos del método de pago a actualizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Método de pago actualizado</returns>
    [HttpPut("{idMetodosPago}")]
    [ProducesResponseType(typeof(ActualizarMetodoPagoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActualizarMetodoPago(
        Guid idMetodosPago,
        [FromBody] ActualizarMetodoPagoRequest request,
        CancellationToken cancellationToken)
    {
        if (request.IdMetodosPago != idMetodosPago)
        {
            return BadRequest(new { error = "El ID del método de pago en la ruta no coincide con el del body" });
        }

        _logger.LogInformation(
            "Actualizando método de pago {IdMetodosPago}",
            idMetodosPago);

        var usuarioAuditoria = User.Identity?.Name ?? "sistema";

        var resultado = await _actualizarCasoDeUso.EjecutarAsync(request, usuarioAuditoria, cancellationToken);

        if (resultado.EsFallido)
        {
            if (resultado.Errores.Any(e => e.Contains("No se encontró")))
            {
                return NotFound(new { errores = resultado.Errores });
            }
            _logger.LogWarning(
                "Error al actualizar método de pago: {Errores}",
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation(
            "Método de pago {MetodoPagoId} actualizado exitosamente",
            resultado.Valor?.IdMetodosPago);

        return Ok(resultado.Valor);
    }

    /// <summary>
    /// Elimina (soft delete) un método de pago
    /// </summary>
    /// <param name="idMetodosPago">ID del método de pago</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Método de pago eliminado</returns>
    [HttpDelete("{idMetodosPago}")]
    [ProducesResponseType(typeof(EliminarMetodoPagoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EliminarMetodoPago(
        Guid idMetodosPago,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Eliminando método de pago {IdMetodosPago}",
            idMetodosPago);

        var request = new EliminarMetodoPagoRequest
        {
            IdMetodosPago = idMetodosPago
        };

        var usuarioAuditoria = User.Identity?.Name ?? "sistema";

        var resultado = await _eliminarCasoDeUso.EjecutarAsync(request, usuarioAuditoria, cancellationToken);

        if (resultado.EsFallido)
        {
            if (resultado.Errores.Any(e => e.Contains("No se encontró")))
            {
                return NotFound(new { errores = resultado.Errores });
            }
            _logger.LogWarning(
                "Error al eliminar método de pago: {Errores}",
                string.Join(", ", resultado.Errores));
            return BadRequest(new { errores = resultado.Errores });
        }

        _logger.LogInformation(
            "Método de pago {MetodoPagoId} eliminado exitosamente",
            resultado.Valor?.IdMetodosPago);

        return Ok(resultado.Valor);
    }
}
