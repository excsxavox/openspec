using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para operaciones de consulta de ventas
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class VentasControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string MensajeErrorAutorizacion = "Error de autorización";

    private readonly ILoggerPort _loggerEventGrid;
    private readonly ConsultarVentasConClienteCasoDeUso _consultarVentasConClienteCasoDeUso;

    public VentasControlador(
        ILoggerPort loggerEventGrid,
        ConsultarVentasConClienteCasoDeUso consultarVentasConClienteCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarVentasConClienteCasoDeUso = consultarVentasConClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarVentasConClienteCasoDeUso));
    }

    /// <summary>
    /// Consulta una lista de ventas con información de clientes y filtro opcional por estado
    /// </summary>
    /// <param name="idCatEstado">Filtro opcional por estado de la venta</param>
    /// <param name="pagina">Número de página para paginación (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página para paginación (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ventas con información de clientes que coinciden con los filtros</returns>
    [HttpGet("ventas")]
    [ProducesResponseType(typeof(RespuestaApi<RespuestaConsultaRepositorio<VentaConClienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarVentas(
        [FromQuery] string? idCatEstado = null,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener idCompania del token (IdTenant de CompaniaNegocio)
            // Si viene en el token, se filtrará por este idCompania en la consulta de ventas
            var idCompania = User.ObtenerIdCompania();

            var request = new ConsultarVentasRequest(
                IdCatEstado: idCatEstado);

            // Pasar IdCompania del token para filtrar las ventas por compañía
            // Si viene en el token, se aplicará el filtro; si es null, no se filtrará por compañía
            var resultado = await _consultarVentasConClienteCasoDeUso.EjecutarAsync(
                request,
                idCompania, // IdTenant de CompaniaNegocio del token (puede ser null)
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.Ok(resultado, "Ventas consultadas exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            _loggerEventGrid.Error($"{MensajeErrorAutorizacion} al consultar ventas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.BadRequest(MensajeErrorAutorizacion, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar ventas", ex,
                new Dictionary<string, string> { { ClaveLogMensaje, ex.Message } });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar ventas");
        }
    }
}
