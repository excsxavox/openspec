using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.FichaClienteCallCenter.v1;

/// <summary>
/// Endpoint centralizado de ficha cliente para call center.
/// Recibe la cédula (número de identificación) del interviniente; se buscan todos los intervinientes con esa cédula y por cada uno se obtiene IdAffinity y se llama a cada API externa (incidentes, cancelaciones, control-calidad, citas, servicio-cliente, welcome-campaign, complaint).
/// Si hay N intervinientes con esa cédula se realizan N conjuntos de llamadas al external y se devuelve una ficha por cada cliente.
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
/// Obtiene la ficha cliente call center por cédula: se buscan todos los intervinientes con esa cédula; por cada uno se obtiene IdAffinity y se llama a cada API externa (incidentes, cancelaciones, control-calidad, citas, servicio-cliente, welcome-campaign, complaint).
/// Devuelve una ficha por cada cliente (IdAffinity) encontrado con esa cédula.
/// Cuando <paramref name="esSponsor"/> es true, se filtra la respuesta por la compañía del usuario (companyId = idAffinity del sponsor en companiaNegocio).
/// </summary>
    /// <param name="numeroIdentificacion">Número de identificación (cédula) del interviniente.</param>
    /// <param name="esSponsor">True si el usuario es sponsor con compañía asignada y se debe filtrar por esa compañía (companyId); false por defecto.</param>
    /// <param name="idSponsor">GUID de la compañía para filtrar. Opcional cuando esSponsor es true; si no se envía se usa IdCompania del token.</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de fichas, una por cada cliente con esa cédula (cada ficha contiene ítems por API externa)</returns>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<FichaClienteCallCenterRespuestaPorCedula>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerFichaClienteCallCenter(
        [FromQuery] string? numeroIdentificacion,
        [FromQuery] bool esSponsor = false,
        [FromQuery] Guid? idSponsor = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cedula = numeroIdentificacion?.Trim() ?? string.Empty;
            var idSponsorFiltro = esSponsor ? (idSponsor ?? User.ObtenerIdCompania()) : null;
            _loggerEventGrid.Info("Consulta ficha cliente call center por cédula", new Dictionary<string, string>
            {
                { ClaveLogAccion, AccionFichaClienteCallCenter },
                { "NumeroIdentificacion", cedula },
                { "EsSponsor", esSponsor.ToString() },
                { "IdSponsor", idSponsorFiltro?.ToString() ?? "null" }
            });

            if (string.IsNullOrEmpty(cedula))
            {
                return this.BadRequest("El parámetro numeroIdentificacion (cédula) es requerido.");
            }

            var respuesta = await _obtenerFichaClienteCallCenterCasoDeUso.EjecutarAsync(
                new FichaClienteCallCenterRequest(cedula, idSponsorFiltro),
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
                    { "NumeroIdentificacion", numeroIdentificacion ?? string.Empty },
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener ficha cliente call center");
        }
    }
}
