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
    private readonly CrearSolicitudCasoDeUso _crearSolicitudCasoDeUso;
    private readonly ConsultarRequerimientosCasoDeUso _consultarRequerimientosCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    private const string ClaveAccion = "Accion";
    private const string ClaveMensaje = "Mensaje";
    private const string ClaveError = "Error";

    private const string AccionCrearRequerimiento = "CrearRequerimiento";
    private const string AccionConsultarRequerimientos = "ConsultarRequerimientos";
    private const string ErrorValidacion = "ErrorValidacion";
    private const string ErrorAutenticacion = "ErrorAutenticacion";
    private const string ErrorGeneral = "ErrorGeneral";

    public RequerimientosControlador(
        CrearSolicitudCasoDeUso crearSolicitudCasoDeUso,
        ConsultarRequerimientosCasoDeUso consultarRequerimientosCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _crearSolicitudCasoDeUso = crearSolicitudCasoDeUso ?? throw new ArgumentNullException(nameof(crearSolicitudCasoDeUso));
        _consultarRequerimientosCasoDeUso = consultarRequerimientosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarRequerimientosCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Crea un nuevo requerimiento de atención al cliente con sus teléfonos de contacto relacionados.
    /// </summary>
    /// <remarks>
    /// Requiere autenticación mediante token JWT en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="solicitud">Datos del requerimiento a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Requerimiento creado con información básica</returns>
    /// <response code="201">Requerimiento creado exitosamente</response>
    /// <response code="400">Error de validación (datos inválidos, teléfonos faltantes, etc.)</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost("requerimientos")]
    [ProducesResponseType(typeof(RespuestaApi<SolicitudCreadaDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearRequerimiento(
        [FromBody] CrearSolicitudSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener ID del usuario desde token JWT para auditoría
            var usuarioAuditoria = ObtenerUsuarioAuditoria();

            var resultado = await _crearSolicitudCasoDeUso.EjecutarAsync(
                solicitud,
                usuarioAuditoria,
                cancellationToken);

            var respuesta = new RespuestaApi<SolicitudCreadaDto>(resultado, 201, "Requerimiento creado exitosamente");
            return CreatedAtAction(
                nameof(CrearRequerimiento),
                new { idSolicitud = resultado.IdSolicitud },
                respuesta);
        }
        catch (UnauthorizedAccessException ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Info(
                "Error de autenticación al crear requerimiento",
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionCrearRequerimiento },
                    { ClaveError, ErrorAutenticacion },
                    { ClaveMensaje, mensaje }
                });
            var respuesta = RespuestaApi.Error(401, "Token inválido o no proporcionado", new List<string> { mensaje });
            return this.Respuesta(respuesta);
        }
        catch (ValidacionDominioExcepcion ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Info(
                "Error de validación al crear requerimiento",
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionCrearRequerimiento },
                    { ClaveError, ErrorValidacion },
                    { ClaveMensaje, mensaje }
                });
            return this.BadRequest("Error de validación", mensaje);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Error(
                "Error al crear requerimiento",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionCrearRequerimiento },
                    { ClaveError, ErrorGeneral },
                    { ClaveMensaje, mensaje }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al crear el requerimiento");
        }
    }

    /// <summary>
    /// Consulta requerimientos con los filtros especificados. Y parámetros de paginación opcionales.
    /// </summary>
    /// <remarks>
    /// Requiere autenticación mediante token JWT en el header: Authorization: Bearer {token}
    /// 
    /// Paginación:
    /// - Si se proporcionan query params ?pagina=1&amp;tamanoPagina=25, la respuesta será paginada.
    /// - Si NO se proporcionan, se retornan todos los datos sin paginación.
    /// 
    /// Ejemplo con paginación:
    /// POST /api/requerimientos/v1/requerimientos/consultar?pagina=1&amp;tamanoPagina=25
    /// Body: { "idCatEstadoSolicitud": "PROCESO", "fechaDesde": "01/01/2025", "fechaHasta": "31/01/2025" }
    /// 
    /// Ejemplo sin paginación:
    /// POST /api/requerimientos/v1/requerimientos/consultar
    /// Body: { "idCatEstadoSolicitud": "PROCESO" }
    /// </remarks>
    /// <param name="request">Filtros de la consulta</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de requerimientos con información de paginación si se solicitó</returns>
    /// <response code="200">Consulta completada exitosamente (con o sin paginación)</response>
    /// <response code="400">Error de validación (parámetros de paginación inválidos)</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    /// <response code="500">Error interno del servidor</response>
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
            var respuesta = RespuestaApi.Error(401, "Token inválido o no proporcionado", new List<string> { mensaje });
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
    /// Obtiene el usuario de auditoría desde el token JWT
    /// Retorna el ID del usuario como string para guardar en campos de auditoría
    /// </summary>
    /// <returns>ID del usuario como string</returns>
    private string ObtenerUsuarioAuditoria()
    {
        try
        {
            var idUsuario = User.ObtenerIdUsuario();
            return idUsuario.ToString();
        }
        catch (UnauthorizedAccessException)
        {
            // Si no hay token válido, lanzar excepción
            throw new UnauthorizedAccessException("Token inválido o no proporcionado. Se requiere autenticación.");
        }
    }
}
