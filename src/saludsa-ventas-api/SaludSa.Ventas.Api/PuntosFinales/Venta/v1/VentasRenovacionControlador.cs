using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Infraestructura.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para renovaciones de ventas
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasRenovacionControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogAccion = "Accion";
    private const string UsuarioSistema = "sistema";
    private const string MensajeErrorAutorizacion = "Error de autorización";
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ILoggerPort _loggerEventGrid;
    private readonly RenovarVentaCasoDeUso _renovarVentaCasoDeUso;

    public VentasRenovacionControlador(
        ILoggerPort loggerEventGrid,
        RenovarVentaCasoDeUso renovarVentaCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _renovarVentaCasoDeUso = renovarVentaCasoDeUso ?? throw new ArgumentNullException(nameof(renovarVentaCasoDeUso));
    }

    /// <summary>
    /// Renueva una venta (crea una copia con IdVentasPadre)
    /// Copia todas las condiciones de la venta original, métodos de pago e inmuebles
    /// Los documentos NO se copian porque es un nuevo contrato
    /// </summary>
    [HttpPost("ventas/renovar")]
    [ProducesResponseType(typeof(RespuestaApi<GuardarVentaCompletaResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RenovarVenta(
        [FromBody] RenovarVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Renovación de venta", new Dictionary<string, string>
            {
                { ClaveLogAccion, "RenovarVenta" },
                { "IdVentasPadre", request.IdVentasPadre.ToString() }
            });

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;
            var usuarioAuditoria = User.Identity?.Name ?? UsuarioSistema;

            var resultado = await _renovarVentaCasoDeUso.EjecutarAsync(
                request, idCompania, usuarioAuditoria, cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Venta no encontrada", resultado.Errores);
                }
                return this.BadRequest("Error al renovar venta", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Renovación creada exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al renovar venta", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al renovar venta", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al renovar venta");
        }
    }
}
