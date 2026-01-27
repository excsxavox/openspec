using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;

namespace SaludSa.Requerimientos.Api.PuntosFinales.Requerimientos.v1;

/// <summary>
/// Controlador para operaciones relacionadas con requerimientos de atención al cliente
/// </summary>
[ApiController]
[Route("api/requerimientos/v1")]
[Produces("application/json")]
[Authorize]
public class RequerimientosControlador : ControllerBase
{
    private readonly CrearSolicitudCasoDeUso _crearSolicitudCasoDeUso;
    private readonly ObtenerSolicitudPorIdCasoDeUso _obtenerSolicitudPorIdCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    private const string ClaveAccion = "Accion";
    private const string ClaveMensaje = "Mensaje";
    private const string ClaveError = "Error";
    private const string ClaveIdSolicitud = "IdSolicitud";

    private const string AccionCrearRequerimiento = "CrearRequerimiento";
    private const string AccionObtenerRequerimiento = "ObtenerRequerimientoPorId";
    private const string ErrorValidacion = "ErrorValidacion";
    private const string ErrorAutenticacion = "ErrorAutenticacion";
    private const string ErrorGeneral = "ErrorGeneral";
    private const string ErrorNoEncontrado = "ErrorNoEncontrado";

    public RequerimientosControlador(
        CrearSolicitudCasoDeUso crearSolicitudCasoDeUso,
        ObtenerSolicitudPorIdCasoDeUso obtenerSolicitudPorIdCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _crearSolicitudCasoDeUso = crearSolicitudCasoDeUso ?? throw new ArgumentNullException(nameof(crearSolicitudCasoDeUso));
        _obtenerSolicitudPorIdCasoDeUso = obtenerSolicitudPorIdCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerSolicitudPorIdCasoDeUso));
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
    /// Obtiene un requerimiento por su ID con todos sus datos relacionados (teléfonos de contacto, etc.)
    /// </summary>
    /// <remarks>
    /// Requiere autenticación mediante token JWT en el header: Authorization: Bearer {token}
    /// </remarks>
    /// <param name="idSolicitud">ID de la solicitud a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Requerimiento completo con todos sus datos</returns>
    /// <response code="200">Requerimiento obtenido exitosamente</response>
    /// <response code="401">Token inválido o no proporcionado</response>
    /// <response code="404">Requerimiento no encontrado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpGet("requerimientos")]
    [ProducesResponseType(typeof(RespuestaApi<SolicitudDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerRequerimientoPorId(
        [FromQuery] Guid idSolicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var resultado = await _obtenerSolicitudPorIdCasoDeUso.EjecutarAsync(
                idSolicitud,
                cancellationToken);

            return this.Ok(resultado, "Requerimiento obtenido exitosamente");
        }
        catch (UnauthorizedAccessException ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Info(
                "Error de autenticación al obtener requerimiento",
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerRequerimiento },
                    { ClaveError, ErrorAutenticacion },
                    { ClaveMensaje, mensaje },
                    { ClaveIdSolicitud, idSolicitud.ToString() }
                });
            var respuesta = RespuestaApi.Error(401, "Token inválido o no proporcionado", new List<string> { mensaje });
            return this.Respuesta(respuesta);
        }
        catch (EntidadNoEncontradaExcepcion ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Info(
                "Requerimiento no encontrado",
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerRequerimiento },
                    { ClaveError, ErrorNoEncontrado },
                    { ClaveMensaje, mensaje },
                    { ClaveIdSolicitud, idSolicitud.ToString() }
                });
            return this.NotFound("Requerimiento no encontrado", new List<string> { mensaje });
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            _loggerEventGrid.Error(
                "Error al obtener requerimiento",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveAccion, AccionObtenerRequerimiento },
                    { ClaveError, ErrorGeneral },
                    { ClaveMensaje, mensaje },
                    { ClaveIdSolicitud, idSolicitud.ToString() }
                });
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el requerimiento");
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
