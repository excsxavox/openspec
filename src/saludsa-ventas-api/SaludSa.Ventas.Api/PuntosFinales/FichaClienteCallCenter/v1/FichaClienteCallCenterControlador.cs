using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.FichaClienteCallCenter.v1;

/// <summary>
/// Endpoint centralizado de ficha cliente para call center.
/// Recibe solo idCliente; en base de datos se obtiene IdAffinity y con él se llama a cada API externa (incidentes, cancelaciones, control-calidad, citas, servicio-cliente, welcome-campaign, complaint).
/// Devuelve una lista de ítems (tipo + dato) por cada servicio externo.
/// </summary>
[ApiController]
[Route("api/ventas/v1/fichacliente-callcenter/")]
[Produces("application/json")]
[Tags("Ficha Cliente Call Center")]
public class FichaClienteCallCenterControlador : ControllerBase
{
    private const string ClaveLogAccion = "Accion";
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdCliente = "IdCliente";
    private const string AccionFichaClienteCallCenter = "ObtenerFichaClienteCallCenter";

    private readonly ILoggerPort _loggerEventGrid;
    private readonly IObtenerFichaClienteCallCenterCasoDeUso _obtenerFichaClienteCallCenterCasoDeUso;

    /// <summary>
    /// Inicializa el controlador
    /// </summary>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    /// <param name="obtenerFichaClienteCallCenterCasoDeUso">Caso de uso que resuelve IdAffinity y ejecuta la cadena de manejadores</param>
    public FichaClienteCallCenterControlador(
        ILoggerPort loggerEventGrid,
        IObtenerFichaClienteCallCenterCasoDeUso obtenerFichaClienteCallCenterCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _obtenerFichaClienteCallCenterCasoDeUso = obtenerFichaClienteCallCenterCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerFichaClienteCallCenterCasoDeUso));
    }

/// <summary>
/// Obtiene la ficha cliente call center: con idCliente se busca IdAffinity en BD y se llama a cada API externa (incidentes, cancelaciones, control-calidad, citas, servicio-cliente, welcome-campaign, complaint) con client_id = IdAffinity.
/// Devuelve una lista de ítems con tipo y dato de cada servicio.
/// </summary>
    /// <param name="idCliente">ID del cliente (Guid); con él se busca IdAffinity en base de datos para las llamadas externas</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de ítems (tipo, data) por cada API externa</returns>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<FichaClienteCallCenterRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerFichaClienteCallCenter(
        [FromQuery] Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta ficha cliente call center", new Dictionary<string, string>
            {
                { ClaveLogAccion, AccionFichaClienteCallCenter },
                { ClaveLogIdCliente, idCliente.ToString() }
            });

            if (idCliente == Guid.Empty)
            {
                return this.BadRequest("El parámetro idCliente es requerido.");
            }

            var respuesta = await _obtenerFichaClienteCallCenterCasoDeUso.EjecutarAsync(
                new FichaClienteCallCenterRequest(idCliente),
                cancellationToken);

            return this.Ok(respuesta, "Ficha cliente call center obtenida exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener ficha cliente call center",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener ficha cliente call center");
        }
    }
}
