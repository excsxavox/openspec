using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Api.PuntosFinales.Proveedor.v1;

/// <summary>
/// Controlador para consultar servicios de asistencia por cliente y compañía (CustomerSupport getAssistanceServicesByClientCompany) vía proveedor de conexión externa.
/// </summary>
[ApiController]
[Route("api/ventas/v1/proveedor/")]
[Produces("application/json")]
public class ConsultarProveedorControlador : ControllerBase
{
    private const string MensajeParametrosRequeridos = "clientIdentification y assistanceCompanyId son requeridos";

    private readonly IServicioServiciosAsistenciaPorClienteCompania _servicioServiciosAsistencia;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del controlador de consulta de proveedor (servicios de asistencia).
    /// </summary>
    /// <param name="servicioServiciosAsistencia">Servicio que obtiene los servicios de asistencia por cliente y compañía vía gRPC.</param>
    /// <param name="loggerEventGrid">Logger para eventos y excepciones.</param>
    public ConsultarProveedorControlador(
        IServicioServiciosAsistenciaPorClienteCompania servicioServiciosAsistencia,
        ILoggerPort loggerEventGrid)
    {
        _servicioServiciosAsistencia = servicioServiciosAsistencia ?? throw new ArgumentNullException(nameof(servicioServiciosAsistencia));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los servicios de asistencia por identificación de cliente y ID de compañía de asistencia (CustomerSupport getAssistanceServicesByClientCompany).
    /// </summary>
    /// <param name="clientIdentification">Identificación del cliente.</param>
    /// <param name="assistanceCompanyId">ID de la compañía de asistencia.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con status, data (spouse, assistances_list), error y message.</returns>
    /// <response code="200">Servicios de asistencia obtenidos (puede incluir status false si el API externo devuelve error).</response>
    /// <response code="400">Parámetros de consulta faltantes o inválidos.</response>
    /// <response code="502">No se pudo obtener la información desde el servicio externo.</response>
    /// <response code="500">Error interno del servidor.</response>
    [HttpGet("serviciosDeAsistenciaPorEmpresaCliente")]
    [ProducesResponseType(typeof(RespuestaApi<ServiciosAsistenciaClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerServiciosAsistencia(
        [FromQuery] string? clientIdentification,
        [FromQuery] string? assistanceCompanyId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(clientIdentification) || string.IsNullOrWhiteSpace(assistanceCompanyId))
        {
            return BadRequest(MensajeParametrosRequeridos);
        }

        try
        {
            var resultado = await _servicioServiciosAsistencia.ObtenerServiciosAsistenciaAsync(
                clientIdentification,
                assistanceCompanyId,
                cancellationToken);

            if (resultado is null)
            {
                return StatusCode(StatusCodes.Status502BadGateway, "No se pudo obtener la información desde el servicio de conexión externa.");
            }

            return this.Ok(resultado, "Servicios de asistencia obtenidos.");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener servicios de asistencia por cliente y compañía", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener servicios de asistencia.");
        }
    }
}
