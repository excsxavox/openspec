using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.GestionFichaCliente.v1;

/// <summary>
/// Controlador para la gestión de ficha de cliente.
/// Expone APIs para control de calidad, cancelaciones, servicio al cliente y siniestros.
/// </summary>
[ApiController]
[Route("api/ventas/v1/gestion-ficha-cliente/")]
[Produces("application/json")]
[Tags("Gestión Ficha Cliente")]
public class GestionFichaClienteControlador : ControllerBase
{
    private const string ClaveLogAccion = "Accion";
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdCliente = "IdCliente";
    private const string AccionControlCalidad = "ObtenerControlCalidad";
    private const string AccionCancelaciones = "ObtenerCancelaciones";
    private const string AccionServicioCliente = "ObtenerServicioCliente";
    private const string AccionSiniestros = "ObtenerSiniestros";

    private readonly ILoggerPort _loggerEventGrid;
    private readonly IConsultarControlCalidadClienteCasoDeUso _consultarControlCalidadCasoDeUso;
    private readonly IConsultarCancelacionesClienteCasoDeUso _consultarCancelacionesCasoDeUso;
    private readonly IConsultarServicioClienteCasoDeUso _consultarServicioClienteCasoDeUso;
    private readonly IConsultarSiniestrosClienteCasoDeUso _consultarSiniestrosCasoDeUso;

    /// <summary>
    /// Inicializa el controlador de gestión de ficha cliente
    /// </summary>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    /// <param name="consultarControlCalidadCasoDeUso">Caso de uso para consultar controles de calidad</param>
    /// <param name="consultarCancelacionesCasoDeUso">Caso de uso para consultar cancelaciones</param>
    /// <param name="consultarServicioClienteCasoDeUso">Caso de uso para consultar servicios al cliente</param>
    /// <param name="consultarSiniestrosCasoDeUso">Caso de uso para consultar siniestros</param>
    public GestionFichaClienteControlador(
        ILoggerPort loggerEventGrid,
        IConsultarControlCalidadClienteCasoDeUso consultarControlCalidadCasoDeUso,
        IConsultarCancelacionesClienteCasoDeUso consultarCancelacionesCasoDeUso,
        IConsultarServicioClienteCasoDeUso consultarServicioClienteCasoDeUso,
        IConsultarSiniestrosClienteCasoDeUso consultarSiniestrosCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarControlCalidadCasoDeUso = consultarControlCalidadCasoDeUso ?? throw new ArgumentNullException(nameof(consultarControlCalidadCasoDeUso));
        _consultarCancelacionesCasoDeUso = consultarCancelacionesCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCancelacionesCasoDeUso));
        _consultarServicioClienteCasoDeUso = consultarServicioClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarServicioClienteCasoDeUso));
        _consultarSiniestrosCasoDeUso = consultarSiniestrosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarSiniestrosCasoDeUso));
    }

    /// <summary>
    /// Obtiene los controles de calidad de un determinado cliente
    /// </summary>
    /// <param name="idCliente">ID del cliente (requerido)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Controles de calidad del cliente</returns>
    [HttpGet("control-calidad")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarControlCalidadClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerControlCalidad(
        [FromQuery] Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de controles de calidad del cliente", new Dictionary<string, string>
            {
                { ClaveLogAccion, AccionControlCalidad },
                { ClaveLogIdCliente, idCliente.ToString() }
            });

            if (idCliente == Guid.Empty)
            {
                return this.BadRequest("El idCliente es requerido");
            }

            var respuesta = await _consultarControlCalidadCasoDeUso.EjecutarAsync(
                new ConsultarControlCalidadClienteRequest(idCliente),
                cancellationToken);

            return this.Ok(respuesta, "Controles de calidad obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener controles de calidad del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener controles de calidad");
        }
    }

    /// <summary>
    /// Obtiene cancelaciones de contrato de un cliente
    /// </summary>
    /// <param name="idCliente">ID del cliente (requerido)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Cancelaciones del cliente</returns>
    [HttpGet("cancelaciones")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarCancelacionesClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerCancelaciones(
        [FromQuery] Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de cancelaciones del cliente", new Dictionary<string, string>
            {
                { ClaveLogAccion, AccionCancelaciones },
                { ClaveLogIdCliente, idCliente.ToString() }
            });

            if (idCliente == Guid.Empty)
            {
                return this.BadRequest("El idCliente es requerido");
            }

            var respuesta = await _consultarCancelacionesCasoDeUso.EjecutarAsync(
                new ConsultarCancelacionesClienteRequest(idCliente),
                cancellationToken);

            return this.Ok(respuesta, "Cancelaciones obtenidas exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener cancelaciones del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener cancelaciones");
        }
    }

    /// <summary>
    /// Obtiene los servicios al cliente.
    /// Para consumir CustomerSupport getAssistanceServicesByClientCompany enviar clientIdentification y assistanceCompanyId (ej: 4 y 4).
    /// </summary>
    /// <param name="idCliente">ID del cliente (opcional)</param>
    /// <param name="clientIdentification">Identificación del cliente para CustomerSupport (opcional)</param>
    /// <param name="assistanceCompanyId">ID de la compañía de asistencia para CustomerSupport (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Estructura: status, data (spouse, assistances_list), error, message</returns>
    [HttpGet("servicio-cliente")]
    [ProducesResponseType(typeof(RespuestaApi<ServiciosAsistenciaClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerServicioCliente(
        [FromQuery] Guid? idCliente = null,
        [FromQuery] string? clientIdentification = null,
        [FromQuery] string? assistanceCompanyId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de servicios al cliente", new Dictionary<string, string>
            {
                { ClaveLogAccion, AccionServicioCliente },
                { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                { "ClientIdentification", clientIdentification ?? "null" },
                { "AssistanceCompanyId", assistanceCompanyId ?? "null" }
            });

            var respuesta = await _consultarServicioClienteCasoDeUso.EjecutarAsync(
                new ConsultarServicioClienteRequest(idCliente, clientIdentification, assistanceCompanyId),
                cancellationToken);

            return this.Ok(respuesta, "Servicios al cliente obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener servicios al cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente?.ToString() ?? "null" },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener servicios al cliente");
        }
    }

    /// <summary>
    /// Obtiene los siniestros de un determinado cliente
    /// </summary>
    /// <param name="idCliente">ID del cliente (requerido)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Siniestros del cliente</returns>
    [HttpGet("siniestros")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarSiniestrosClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerSiniestros(
        [FromQuery] Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de siniestros del cliente", new Dictionary<string, string>
            {
                { ClaveLogAccion, AccionSiniestros },
                { ClaveLogIdCliente, idCliente.ToString() }
            });

            if (idCliente == Guid.Empty)
            {
                return this.BadRequest("El idCliente es requerido");
            }

            var respuesta = await _consultarSiniestrosCasoDeUso.EjecutarAsync(
                new ConsultarSiniestrosClienteRequest(idCliente),
                cancellationToken);

            return this.Ok(respuesta, "Siniestros obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener siniestros del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener siniestros");
        }
    }
}
