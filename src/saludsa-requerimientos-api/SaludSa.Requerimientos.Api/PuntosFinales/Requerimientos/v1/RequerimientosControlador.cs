using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;

namespace SaludSa.Requerimientos.Api.PuntosFinales.Requerimientos.v1;

/// <summary>
/// Controlador para operaciones relacionadas con requerimientos de atención al cliente
/// </summary>
[ApiController]
[ValidarPaginacion] // Valida automáticamente los parámetros de paginación en todos los endpoints
[Route("api/requerimientos/v1")]
[Produces("application/json")]
[Authorize]
public class RequerimientosControlador : ControllerBase
{
    private readonly GenerarRequerimientoCasoDeUso _generarRequerimientoCasoDeUso;
    private readonly CrearSolicitudCasoDeUso _crearSolicitudCasoDeUso;
    private readonly ConsultarRequerimientosCasoDeUso _consultarRequerimientosCasoDeUso;
    private readonly ObtenerProductosRequerimientoCasoDeUso _obtenerProductosRequerimientoCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    private const string ClaveAccion = "Accion";
    private const string ClaveMensaje = "Mensaje";
    private const string ClaveError = "Error";

    private const string MensajeTokenSinIdTenant = "El token JWT no contiene el claim id_compania (IdTenant)";
    private const string MensajeTokenInvalido = "Token inválido o no proporcionado";
    private const string MensajeTituloErrorValidacion = "Error de validación";

    private const string AccionCrearRequerimiento = "CrearRequerimiento";
    private const string AccionCrearSolicitudPersistida = "CrearSolicitudPersistida";
    private const string AccionConsultarRequerimientos = "ConsultarRequerimientos";
    private const string AccionObtenerProductosRequerimiento = "ObtenerProductosRequerimiento";
    private const string ErrorValidacion = "ErrorValidacion";
    private const string ErrorAutenticacion = "ErrorAutenticacion";
    private const string ErrorGeneral = "ErrorGeneral";

    /// <summary>
    /// Constructor del controlador
    /// </summary>
    /// <param name="generarRequerimientoCasoDeUso">Caso de uso para generar requerimientos en Affinity API</param>
    /// <param name="crearSolicitudCasoDeUso">Caso de uso para persistir solicitudes en base de datos local</param>
    /// <param name="consultarRequerimientosCasoDeUso">Caso de uso para consultar requerimientos</param>
    /// <param name="obtenerProductosRequerimientoCasoDeUso">Caso de uso para obtener productos de requerimiento</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public RequerimientosControlador(
        GenerarRequerimientoCasoDeUso generarRequerimientoCasoDeUso,
        CrearSolicitudCasoDeUso crearSolicitudCasoDeUso,
        ConsultarRequerimientosCasoDeUso consultarRequerimientosCasoDeUso,
        ObtenerProductosRequerimientoCasoDeUso obtenerProductosRequerimientoCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _generarRequerimientoCasoDeUso = generarRequerimientoCasoDeUso ?? throw new ArgumentNullException(nameof(generarRequerimientoCasoDeUso));
        _crearSolicitudCasoDeUso = crearSolicitudCasoDeUso ?? throw new ArgumentNullException(nameof(crearSolicitudCasoDeUso));
        _consultarRequerimientosCasoDeUso = consultarRequerimientosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarRequerimientosCasoDeUso));
        _obtenerProductosRequerimientoCasoDeUso = obtenerProductosRequerimientoCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerProductosRequerimientoCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Genera un nuevo requerimiento en Affinity API mediante conexion-externa-api.
    /// </summary>
    /// <remarks>
    /// Requiere autenticación mediante token JWT en el header: Authorization: Bearer {token}
    /// 
    /// El endpoint genera un requerimiento en Affinity API con la siguiente información:
    /// - Datos básicos del requerimiento (identificación, cliente Affinity, tipo de solicitud, tipo de solicitante)
    /// - Información del solicitante (nombre y relación con titular)
    /// - Observaciones opcionales
    /// - Teléfono de contacto (se extrae el teléfono principal de la lista)
    /// 
    /// Validaciones:
    /// - Identificacion es requerida (string no vacío)
    /// - ClientId es requerido (int mayor que cero, Affinity client ID)
    /// - ContractId es requerido (int mayor que cero, Affinity contract ID)
    /// - IdCatTipoSolicitud es requerido y debe ser parseable a int mayor que cero
    /// - IdCatTipoSolicitante es requerido y debe ser parseable a int mayor que cero
    /// - NombreSolicitante es requerido
    /// - RelacionConTitular es requerida
    /// - Debe proporcionar al menos un teléfono de contacto
    /// - El IdTenant se obtiene del token JWT y se convierte a IdAffinity
    /// </remarks>
    /// <param name="solicitud">Datos del requerimiento a generar. Debe incluir:
    /// - Identificacion (string requerido): Número de identificación del cliente
    /// - ClientId (int requerido): ID del cliente en Affinity (obtenido del endpoint GET productos)
    /// - ContractId (int requerido): ID del contrato en Affinity (obtenido del endpoint GET productos)
    /// - IdCatTipoSolicitud (string requerido): ID del tipo de requerimiento (debe ser parseable a int)
    /// - IdCatTipoSolicitante (string requerido): ID del tipo de solicitante (debe ser parseable a int)
    /// - NombreSolicitante (string requerido): Nombre del solicitante
    /// - RelacionConTitular (string requerido): Relación del solicitante con el titular
    /// - Observacion (string opcional): Observaciones adicionales
    /// - TelefonosContacto (List requerido): Lista de teléfonos de contacto (mínimo uno, se usa el principal)
    /// - Otros campos opcionales se mantienen para compatibilidad pero no se usan en el flujo de Affinity
    /// </param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Requerimiento generado exitosamente"
    /// - data: RequerimientoGeneradoDto con:
    ///   - RequirementFlowEventId (int): ID del evento del flujo de requerimiento generado en Affinity
    /// - errors: null
    /// </returns>
    /// <response code="200">Requerimiento generado exitosamente. Retorna RespuestaApi con RequerimientoGeneradoDto en la propiedad data.</response>
    /// <response code="400">Error de validación. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: "Error de validación"
    /// - data: null
    /// - errors: Lista de mensajes de error específicos
    /// </response>
    /// <response code="401">Token inválido o no proporcionado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 401
    /// - message: "Token inválido o no proporcionado"
    /// - data: null
    /// - errors: Lista con el mensaje de error de autenticación
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al generar el requerimiento"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
    [HttpPost("requerimientos")]
    [ProducesResponseType(typeof(RespuestaApi<RequerimientoGeneradoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearRequerimiento(
        [FromBody] CrearSolicitudSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idTenant = User.ObtenerIdCompania();
            
            if (!idTenant.HasValue)
            {
                _loggerEventGrid.Info(
                    "Error de autenticación al generar requerimiento - IdTenant no encontrado",
                    new Dictionary<string, string>
                    {
                        { ClaveAccion, AccionCrearRequerimiento },
                        { ClaveError, ErrorAutenticacion },
                        { ClaveMensaje, MensajeTokenSinIdTenant }
                    });
                var respuesta = RespuestaApi.Error(401, MensajeTokenInvalido, new List<string> { MensajeTokenSinIdTenant });
                return this.Respuesta(respuesta);
            }

            var resultado = await _generarRequerimientoCasoDeUso.EjecutarAsync(
                solicitud,
                idTenant.Value,
                cancellationToken);

            return this.Ok(resultado, "Requerimiento generado exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Info(
                "Error de autenticación al generar requerimiento",
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionCrearRequerimiento },
                    { ClaveError, ErrorAutenticacion },
                    { ClaveMensaje, mensaje }
                });
            var respuesta = RespuestaApi.Error(401, MensajeTokenInvalido, new List<string> { mensaje });
            return this.Respuesta(respuesta);
        }
        catch (ValidacionDominioException ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Info(
                "Error de validación al generar requerimiento",
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionCrearRequerimiento },
                    { ClaveError, ErrorValidacion },
                    { ClaveMensaje, mensaje }
                });
            return this.BadRequest(MensajeTituloErrorValidacion, mensaje);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Error(
                "Error al generar requerimiento",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionCrearRequerimiento },
                    { ClaveError, ErrorGeneral },
                    { ClaveMensaje, mensaje }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al generar el requerimiento");
        }
    }

    /// <summary>
    /// Crea una solicitud en la base de datos local (sin llamar a Affinity).
    /// </summary>
    /// <remarks>
    /// Requiere autenticación JWT. El usuario de auditoría se toma del claim <c>sub</c> (o del nombre si no hay GUID válido).
    /// Para el flujo que registra el requerimiento en Affinity use <c>POST requerimientos</c>.
    /// </remarks>
    /// <param name="solicitud">Mismo cuerpo que en creación vía Affinity; las validaciones de dominio aplican en Core.</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <response code="201">Solicitud persistida.</response>
    /// <response code="400">Error de validación de dominio.</response>
    /// <response code="500">Error al persistir</response>
    [HttpPost("solicitudes")]
    [Tags("Solicitudes")]
    [ProducesResponseType(typeof(RespuestaApi<SolicitudCreadaDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearSolicitud(
        [FromBody] CrearSolicitudSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var usuarioAuditoria = ObtenerUsuarioAuditoriaDesdeClaims();
            var resultado = await _crearSolicitudCasoDeUso.EjecutarAsync(
                solicitud,
                usuarioAuditoria,
                cancellationToken);

            return this.Created(resultado, "Solicitud creada exitosamente");
        }
        catch (ValidacionDominioException ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Info(
                "Error de validación al crear solicitud persistida",
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionCrearSolicitudPersistida },
                    { ClaveError, ErrorValidacion },
                    { ClaveMensaje, mensaje }
                });
            return this.BadRequest(MensajeTituloErrorValidacion, mensaje);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Error(
                "Error al crear solicitud persistida",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionCrearSolicitudPersistida },
                    { ClaveError, ErrorGeneral },
                    { ClaveMensaje, mensaje }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al crear la solicitud");
        }
    }

    /// <summary>
    /// Consulta requerimientos con los filtros especificados y parámetros de paginación opcionales.
    /// </summary>
    /// <remarks>
    /// Requiere autenticación mediante token JWT en el header: Authorization: Bearer {token}
    /// 
    /// Paginación:
    /// - Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada.
    /// - Si NO se proporcionan, se retornan todos los datos sin paginación.
    /// - Los resultados se ordenan por FechaCreacion descendente (más recientes primero).
    /// - Solo se incluyen teléfonos de contacto activos (no eliminados).
    /// 
    /// Filtros disponibles:
    /// - IdSolicitudes: Filtrar por ID específico de solicitud
    /// - IdCatEstadoSolicitud: Filtrar por estado (ej: "PROCESO", "RESUELTO")
    /// - FechaDesde: Filtrar desde una fecha (formato: dd/MM/yyyy)
    /// - FechaHasta: Filtrar hasta una fecha (formato: dd/MM/yyyy)
    /// - IdClientes: Filtrar por ID de cliente
    /// - IdCatTipoSolicitud: Filtrar por tipo de solicitud
    /// - IdUsuarioAsignado: Filtrar por usuario asignado
    /// 
    /// Ejemplo con paginación:
    /// POST /api/requerimientos/v1/requerimientos/consultar?pagina=1&amp;tamanoPagina=25
    /// Body: { "idCatEstadoSolicitud": "PROCESO", "fechaDesde": "01/01/2025", "fechaHasta": "31/01/2025" }
    /// 
    /// Ejemplo sin paginación:
    /// POST /api/requerimientos/v1/requerimientos/consultar
    /// Body: { "idCatEstadoSolicitud": "PROCESO" }
    /// </remarks>
    /// <param name="request">Filtros de la consulta. Todos los campos son opcionales:
    /// - IdSolicitudes (Guid?): ID específico de solicitud
    /// - IdCatEstadoSolicitud (string): Código del estado de solicitud
    /// - FechaDesde (string): Fecha desde en formato dd/MM/yyyy
    /// - FechaHasta (string): Fecha hasta en formato dd/MM/yyyy
    /// - IdClientes (Guid?): ID del cliente
    /// - IdCatTipoSolicitud (string): Código del tipo de solicitud
    /// - IdUsuarioAsignado (Guid?): ID del usuario asignado
    /// </param>
    /// <param name="pagina">Número de página solicitada (inicia en 1). Opcional, null si no hay paginación.
    /// Si se proporciona, también debe proporcionarse tamanoPagina.</param>
    /// <param name="tamanoPagina">Cantidad de registros por página. Opcional, null si no hay paginación.
    /// Si se proporciona, también debe proporcionarse pagina.</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que puede ser de dos tipos:
    /// 
    /// 1. Con paginación (cuando se proporcionan pagina y tamanoPagina):
    /// - success: true
    /// - statusCode: 200
    /// - message: "Consulta exitosa"
    /// - data: DatosPaginados con:
    ///   - datos: Lista de RequerimientoReporteItemDto
    ///   - totalRegistros: Total de registros que cumplen los filtros
    ///   - pagina: Número de página actual
    ///   - tamanoPagina: Tamaño de página solicitado
    ///   - totalPaginas: Total de páginas calculado
    /// - errors: null
    /// 
    /// 2. Sin paginación (cuando NO se proporcionan pagina y tamanoPagina):
    /// - success: true
    /// - statusCode: 200
    /// - message: "Consulta exitosa"
    /// - data: Lista directa de RequerimientoReporteItemDto
    /// - errors: null
    /// 
    /// Cada RequerimientoReporteItemDto incluye:
    /// - IdSolicitudes, IdClientes, IdCatTipoSolicitud, IdCatTipoSolicitante
    /// - NombreSolicitante, RelacionConTitular, Observacion
    /// - IdCatEstadoSolicitud, IdUsuarioAsignado, IdVenta
    /// - IdEjecutivoCallCenter, IdEjecutivoCallCenterAffinity, IdAffinity
    /// - FechaResolucion, ObservacionResolucion
    /// - FechaCreacion, FechaModificacion
    /// - UsuarioCreacion, UsuarioModificacion
    /// - TelefonosContacto: Lista de teléfonos activos con IdCatTipoContacto, IdCatCodigoPais, NumeroTelefono, EsPrincipal
    /// </returns>
    /// <response code="200">Consulta completada exitosamente. Retorna RespuestaApi con:
    /// - DatosPaginados cuando se solicita paginación (incluye totalRegistros, pagina, tamanoPagina, totalPaginas)
    /// - Lista directa cuando NO se solicita paginación
    /// Ambos contienen RequerimientoReporteItemDto con todos los datos del requerimiento y sus teléfonos de contacto activos.
    /// </response>
    /// <response code="400">Error de validación. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: Mensaje de error de validación
    /// - data: null
    /// - errors: Lista de errores específicos (ej: "La página debe ser mayor a 0", "El tamaño de página debe ser mayor a 0")
    /// </response>
    /// <response code="401">Token inválido o no proporcionado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 401
    /// - message: "Token inválido o no proporcionado"
    /// - data: null
    /// - errors: Lista con el mensaje de error de autenticación
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al consultar requerimientos"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
    [HttpPost("requerimientos/consultar")]
    [Tags("Reporte Requerimientos")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<RequerimientoReporteItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<RequerimientoReporteItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarRequerimientos(
        [FromBody] ConsultarRequerimientosRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuestaRepositorio = await _consultarRequerimientosCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio);
        }
        catch (UnauthorizedAccessException ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Info(
                "Error de autenticación al consultar requerimientos",
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionConsultarRequerimientos },
                    { ClaveError, ErrorAutenticacion },
                    { ClaveMensaje, mensaje }
                });
            var respuesta = RespuestaApi.Error(401, MensajeTokenInvalido, new List<string> { mensaje });
            return this.Respuesta(respuesta);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Error(
                "Error al consultar requerimientos",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionConsultarRequerimientos },
                    { ClaveError, ErrorGeneral },
                    { ClaveMensaje, mensaje }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al consultar requerimientos");
        }
    }

    /// <summary>
    /// Obtiene los productos de requerimiento para un cliente desde Affinity API.
    /// </summary>
    /// <remarks>
    /// Requiere autenticación mediante token JWT en el header: Authorization: Bearer {token}
    /// 
    /// El endpoint obtiene los productos de requerimiento asociados a un cliente:
    /// - La identificación del cliente se proporciona como query parameter
    /// - El IdTenant (IdCompania) se extrae automáticamente del token JWT
    /// - El IdTenant se convierte a IdAffinity mediante gRPC a usuarios-api
    /// - Los productos se obtienen desde Affinity API mediante gRPC a conexion-externa-api
    /// 
    /// Validaciones:
    /// - La identificación es requerida y no puede estar vacía
    /// - El token JWT debe contener el claim id_compania (IdTenant)
    /// - El IdAffinity debe estar configurado en CompaniaNegocio para el IdTenant
    /// </remarks>
    /// <param name="identificacion">Identificación del cliente (query parameter requerido)</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Productos obtenidos exitosamente"
    /// - data: Lista de ProductoRequerimientoItemDto con:
    ///   - Plan (string): Nombre del plan/producto
    ///   - ClientId (int): ID del cliente en Affinity
    ///   - StartDate (string): Fecha de inicio del producto
    ///   - EndDate (string): Fecha de fin del producto
    ///   - ContractId (int): ID del contrato
    ///   - CertificateNumber (string): Número de certificado
    /// - errors: null
    /// </returns>
    /// <response code="200">Productos obtenidos exitosamente. Retorna RespuestaApi con lista de ProductoRequerimientoItemDto en la propiedad data.</response>
    /// <response code="400">Error de validación. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 400
    /// - message: "Error de validación"
    /// - data: null
    /// - errors: Lista de mensajes de error específicos (ej: "La identificación es requerida", "El IdTenant no puede ser vacío")
    /// </response>
    /// <response code="401">Token inválido o no proporcionado. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 401
    /// - message: "Token inválido o no proporcionado"
    /// - data: null
    /// - errors: Lista con el mensaje de error de autenticación
    /// </response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al obtener productos de requerimiento"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
    [HttpGet("requerimientos")]
    [ProducesResponseType(typeof(RespuestaApi<List<ProductoRequerimientoItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerProductosRequerimiento(
        [FromQuery] string identificacion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idTenant = User.ObtenerIdCompania();
            
            if (!idTenant.HasValue)
            {
                _loggerEventGrid.Info(
                    "Error de autenticación al obtener productos de requerimiento - IdTenant no encontrado",
                    new Dictionary<string, string>
                    {
                        { ClaveAccion, AccionObtenerProductosRequerimiento },
                        { ClaveError, ErrorAutenticacion },
                        { ClaveMensaje, MensajeTokenSinIdTenant }
                    });
                var respuesta = RespuestaApi.Error(401, MensajeTokenInvalido, new List<string> { MensajeTokenSinIdTenant });
                return this.Respuesta(respuesta);
            }

            if (string.IsNullOrWhiteSpace(identificacion))
            {
                _loggerEventGrid.Info(
                    "Error de validación al obtener productos de requerimiento - Identificación requerida",
                    new Dictionary<string, string>
                    {
                        { ClaveAccion, AccionObtenerProductosRequerimiento },
                        { ClaveError, ErrorValidacion },
                        { ClaveMensaje, "La identificación es requerida" }
                    });
                return this.BadRequest(MensajeTituloErrorValidacion, "La identificación es requerida");
            }

            var solicitud = new ObtenerProductosRequerimientoSolicitud(
                Identificacion: identificacion,
                IdTenant: idTenant.Value);

            var productos = await _obtenerProductosRequerimientoCasoDeUso.EjecutarAsync(
                solicitud,
                cancellationToken);

            return this.Ok(productos, "Productos obtenidos exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Info(
                "Error de autenticación al obtener productos de requerimiento",
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerProductosRequerimiento },
                    { ClaveError, ErrorAutenticacion },
                    { ClaveMensaje, mensaje }
                });
            var respuesta = RespuestaApi.Error(401, MensajeTokenInvalido, new List<string> { mensaje });
            return this.Respuesta(respuesta);
        }
        catch (ValidacionDominioException ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Info(
                "Error de validación al obtener productos de requerimiento",
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerProductosRequerimiento },
                    { ClaveError, ErrorValidacion },
                    { ClaveMensaje, mensaje }
                });
            return this.BadRequest(MensajeTituloErrorValidacion, mensaje);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Error(
                "Error al obtener productos de requerimiento",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerProductosRequerimiento },
                    { ClaveError, ErrorGeneral },
                    { ClaveMensaje, mensaje }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener productos de requerimiento");
        }
    }

    /// <summary>
    /// Obtiene el identificador de usuario para auditoría desde claims (sub / name).
    /// </summary>
    private string ObtenerUsuarioAuditoriaDesdeClaims()
    {
        var idUsuario = User.ObtenerIdUsuarioOpcional();
        if (idUsuario.HasValue)
            return idUsuario.Value.ToString();

        var nombre = User.ObtenerNombreCompleto();
        if (!string.IsNullOrWhiteSpace(nombre))
            return nombre;

        return "sistema";
    }
}
