using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para métodos de pago de ventas
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasMetodosPagoControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogAccion = "Accion";
    private const string UsuarioSistema = "sistema";

    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAgregarMetodoPagoCasoDeUso _agregarMetodoPagoCasoDeUso;

    public VentasMetodosPagoControlador(
        ILoggerPort loggerEventGrid,
        IAgregarMetodoPagoCasoDeUso agregarMetodoPagoCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _agregarMetodoPagoCasoDeUso = agregarMetodoPagoCasoDeUso ?? throw new ArgumentNullException(nameof(agregarMetodoPagoCasoDeUso));
    }

    /// <summary>
    /// Agrega un nuevo método de pago a una venta existente
    /// Puede ser tarjeta de crédito o cuenta bancaria
    /// </summary>
    [HttpPost("ventas/{idVenta}/metodos-pago")]
    [ProducesResponseType(typeof(RespuestaApi<AgregarMetodoPagoResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AgregarMetodoPago(
        Guid idVenta,
        [FromBody] AgregarMetodoPagoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Agregando método de pago a venta", new Dictionary<string, string>
            {
                { ClaveLogAccion, "AgregarMetodoPago" },
                { "IdVentas", idVenta.ToString() },
                { "IdCatTipoMetodoPago", request.IdCatTipoMetodoPago.ToString() }
            });

            if (request.IdVentas != idVenta)
            {
                return this.BadRequest("El IdVentas de la ruta no coincide con el del body");
            }

            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;
            var requestConUsuario = request with { UsuarioCreacion = usuarioAuditoria };

            var resultado = await _agregarMetodoPagoCasoDeUso.EjecutarAsync(
                requestConUsuario, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al agregar método de pago", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Método de pago agregado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al agregar método de pago", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al agregar método de pago");
        }
    }
}
