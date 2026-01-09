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

    public MetodosPagoControlador(
        ILogger<MetodosPagoControlador> logger,
        IConsultarMetodosPagoCasoDeUso consultarCasoDeUso,
        IAgregarMetodoPagoCasoDeUso agregarCasoDeUso)
    {
        _logger = logger;
        _consultarCasoDeUso = consultarCasoDeUso;
        _agregarCasoDeUso = agregarCasoDeUso;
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
}
