using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Proveedores.Aplicacion.Puertos;
using static SaludSa.Ventas.Core.Proveedores.Domain.Enum;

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
    private const string MensajeSolicitudAsistenciaRequerida = "contract_id, request_type_id y user_id son requeridos y deben ser mayores a 0";
    private const string MensajeIdUsuarioAffinityRequerida = "El idAffinity es requerido";
    private const string MensajeContractIdRequerido = "El contract_id es requerido y debe ser mayor a 0";

    private readonly IServicioServiciosAsistenciaPorClienteCompania _servicioServiciosAsistencia;
    private readonly ICrearSolicitudAsistenciaCasoDeUso _crearSolicitudAsistenciaCasoDeUso;
    private readonly IConsultarDatosClienteProveedorCasoDeUso _consultarDatosClienteProveedorCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del controlador de consulta de proveedor (servicios de asistencia).
    /// </summary>
    /// <param name="servicioServiciosAsistencia">Servicio que obtiene los servicios de asistencia por cliente y compañía vía gRPC.</param>
    /// <param name="crearSolicitudAsistenciaCasoDeUso">Caso de uso para crear una solicitud de asistencia en CustomerSupport.</param>
    /// <param name="consultarDatosClienteProveedorCasoDeUso">Caso de uso para consultar datos básicos del cliente desde Ventas.</param>
    /// <param name="loggerEventGrid">Logger para eventos y excepciones.</param>
    public ConsultarProveedorControlador(
        IServicioServiciosAsistenciaPorClienteCompania servicioServiciosAsistencia,
        ICrearSolicitudAsistenciaCasoDeUso crearSolicitudAsistenciaCasoDeUso,
        IConsultarDatosClienteProveedorCasoDeUso consultarDatosClienteProveedorCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _servicioServiciosAsistencia = servicioServiciosAsistencia ?? throw new ArgumentNullException(nameof(servicioServiciosAsistencia));
        _crearSolicitudAsistenciaCasoDeUso = crearSolicitudAsistenciaCasoDeUso ?? throw new ArgumentNullException(nameof(crearSolicitudAsistenciaCasoDeUso));
        _consultarDatosClienteProveedorCasoDeUso = consultarDatosClienteProveedorCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDatosClienteProveedorCasoDeUso));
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

    /// <summary>
    /// Crea una solicitud de asistencia en CustomerSupport (POST api/CustomerSupport/assistanceRequest) vía conexión externa.
    /// </summary>
    /// <param name="body">Cuerpo con contract_id, request_type_id y user_id.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con status, data (customer_service_id), error y message.</returns>
    /// <response code="200">Solicitud creada o respuesta del API externo (puede incluir status false).</response>
    /// <response code="400">Parámetros del body faltantes o inválidos.</response>
    /// <response code="502">No se pudo crear la solicitud en el servicio externo.</response>
    /// <response code="500">Error interno del servidor.</response>
    [HttpPost("solicitudAsistencia")]
    [ProducesResponseType(typeof(RespuestaApi<CrearSolicitudAsistenciaResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearSolicitudAsistencia(
        [FromBody] CrearSolicitudAsistenciaRequest? body,
        CancellationToken cancellationToken = default)
    {
        if (body is null || (int)body.RequestTypeId <= 0 || body.ContractId <= 0)
            return BadRequest(MensajeSolicitudAsistenciaRequerida);

        var idUsuarioAffinity = User.ObtenerIdAffinity();
        if (idUsuarioAffinity is null)
            return BadRequest(MensajeIdUsuarioAffinityRequerida);

        try
        {
            var resultado = await _crearSolicitudAsistenciaCasoDeUso.EjecutarAsync(
                body.ContractId,
                body.RequestTypeId,
                (int)idUsuarioAffinity.Value,
                cancellationToken);

            if (resultado is null)
            {
                return StatusCode(StatusCodes.Status502BadGateway, "No se pudo crear la solicitud de asistencia en el servicio de conexión externa.");
            }

            var mensaje = body.RequestTypeId switch
            {
                TipoAsistencia.ConfirmarConsulta => "Consulta confirmada",
                TipoAsistencia.ConfirmarAsistencia => "Asistencia confirmada",
                _ => "Solicitud procesada"
            };

            return this.Ok(resultado, mensaje);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear solicitud de asistencia", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al crear solicitud de asistencia.");
        }
    }

    /// <summary>
    /// Obtiene datos básicos del cliente (número de identificación, correo y teléfonos)
    /// desde las tablas de Ventas (Intervinientes, Clientes y Contactos).
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Datos básicos del cliente para consumo del proveedor.</returns>
    /// <response code="200">Datos del cliente obtenidos exitosamente.</response>
    /// <response code="400">El número de identificación no fue proporcionado.</response>
    /// <response code="404">No se encontraron datos para el número de identificación proporcionado.</response>
    /// <response code="500">Error interno del servidor.</response>
    [HttpGet("datosCliente")]
    [ProducesResponseType(typeof(RespuestaApi<DatosClienteProveedorResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerDatosCliente(
        [FromQuery] string? numeroIdentificacion,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroIdentificacion))
        {
            return BadRequest("El número de Identificacion es requerido.");
        }

        try
        {
            var resultado = await _consultarDatosClienteProveedorCasoDeUso.EjecutarAsync(
                new ConsultarDatosClienteProveedorRequest(numeroIdentificacion),
                cancellationToken);

            if (resultado is null)
            {
                return NotFound("No se encontraron datos para el número de identificación proporcionado.");
            }

            return this.Ok(resultado, "Datos de cliente obtenidos exitosamente.");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener datos de cliente para proveedor", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener datos de cliente para proveedor.");
        }
    }

    /// <summary>
    /// Obtiene el contacto (correo y teléfonos) del titular de la venta asociada al IdContratoAffinity.
    /// </summary>
    /// <param name="contractId">ID del contrato Affinity (IdContratoAffinity de la venta).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Contacto del titular (IdContratoAffinity, Correo, Telefonos) o null si no existe.</returns>
    /// <response code="200">Contacto obtenido exitosamente.</response>
    /// <response code="400">El contract_id no fue proporcionado o no es válido.</response>
    /// <response code="404">No se encontró venta o contacto para el contract_id proporcionado.</response>
    /// <response code="500">Error interno del servidor.</response>
    [HttpGet("contactoVentaCliente")]
    [ProducesResponseType(typeof(RespuestaApi<ContactoVentaClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerContactoVentaCliente(
        [FromQuery(Name = "contract_id")] long? contractId,
        CancellationToken cancellationToken = default)
    {
        if (!contractId.HasValue || contractId.Value <= 0)
        {
            return BadRequest(MensajeContractIdRequerido);
        }

        try
        {
            var resultado = await _consultarDatosClienteProveedorCasoDeUso.ObtenerContactoVentaClienteAsync(
                contractId.Value,
                cancellationToken);

            if (resultado is null)
            {
                return NotFound("No se encontró venta o contacto para el contract_id proporcionado.");
            }

            return this.Ok(resultado, "Contacto de venta obtenido exitosamente.");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener contacto de venta por IdContratoAffinity", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener contacto de venta.");
        }
    }
}
