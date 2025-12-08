using Microsoft.AspNetCore.Mvc;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.CasosDeUso;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Autenticacion.Api.PuntosFinales.Autenticacion.v1;

/// <summary>
/// Controlador principal de Autenticación - API REST para el cliente Angular
/// </summary>
[ApiController]
[Route("api/v1/autenticacion")]
[Produces("application/json")]
public class AutenticacionControlador : ControllerBase
{
    private readonly ValidarCorreoCasoDeUso _validarCorreoCasoDeUso;
    private readonly DevolucionLlamadaCasoDeUso _devolucionLlamadaCasoDeUso;
    private readonly RefrescarTokenCasoDeUso _refrescarTokenCasoDeUso;
    private readonly CerrarSesionCasoDeUso _cerrarSesionCasoDeUso;
    private readonly ILogger<AutenticacionControlador> _logger;

    public AutenticacionControlador(
        ValidarCorreoCasoDeUso validarCorreoCasoDeUso,
        DevolucionLlamadaCasoDeUso devolucionLlamadaCasoDeUso,
        RefrescarTokenCasoDeUso refrescarTokenCasoDeUso,
        CerrarSesionCasoDeUso cerrarSesionCasoDeUso,
        ILogger<AutenticacionControlador> logger)
    {
        _validarCorreoCasoDeUso = validarCorreoCasoDeUso;
        _devolucionLlamadaCasoDeUso = devolucionLlamadaCasoDeUso;
        _refrescarTokenCasoDeUso = refrescarTokenCasoDeUso;
        _cerrarSesionCasoDeUso = cerrarSesionCasoDeUso;
        _logger = logger;
    }

    /// <summary>
    /// Endpoint principal: Valida un correo y genera URL de autenticación OAuth
    /// </summary>
    /// <param name="solicitud">Correo electrónico a validar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>URL de autenticación OAuth según tipo de usuario</returns>
    /// <response code="200">Correo válido, retorna URL OAuth</response>
    /// <response code="400">Correo inválido o formato incorrecto</response>
    /// <response code="404">Usuario no encontrado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost("validar-correo")]
    [ProducesResponseType(typeof(RespuestaBase<ValidarCorreoRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<RespuestaBase<ValidarCorreoRespuesta>>> ValidarCorreo(
        [FromBody] ValidarCorreoSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Solicitud de validación de correo recibida desde: {IP}",
                HttpContext.Connection.RemoteIpAddress);

            var resultado = await _validarCorreoCasoDeUso.EjecutarAsync(solicitud, cancellationToken);

            return Ok(new RespuestaBase<ValidarCorreoRespuesta>(
                datos: resultado,
                esExitoso: true,
                mensaje: "Correo validado correctamente"
            ));
        }
        catch (UsuarioNoEncontradoExcepcion ex)
        {
            _logger.LogWarning(ex, "Usuario no encontrado");
            
            return NotFound(new RespuestaError(
                mensaje: ex.Message,
                codigoError: "USUARIO_NO_ENCONTRADO")
            {
                IdTraza = HttpContext.TraceIdentifier
            });
        }
        catch (ValidacionDominioExcepcion ex)
        {
            _logger.LogWarning(ex, "Error de validación");
            
            return BadRequest(new RespuestaError(
                mensaje: ex.Message,
                codigoError: "VALIDACION_FALLIDA")
            {
                IdTraza = HttpContext.TraceIdentifier
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al validar correo");
            
            return StatusCode(500, new RespuestaError(
                mensaje: "Error interno del servidor",
                codigoError: "ERROR_INTERNO")
            {
                IdTraza = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Endpoint de salud para verificar el estado del servicio
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health()
    {
        return Ok(new
        {
            servicio = "Autenticacion API",
            estado = "operativo",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Callback OAuth: Procesa la devolución de llamada después de autenticación con Microsoft
    /// </summary>
    /// <param name="solicitud">Código y state de OAuth</param>
    /// <returns>Tokens JWT propios (access y refresh)</returns>
    /// <response code="200">Autenticación exitosa, retorna tokens</response>
    /// <response code="400">State inválido o código incorrecto</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost("devolucion-llamada")]
    [ProducesResponseType(typeof(RespuestaBase<TokenRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<RespuestaBase<TokenRespuesta>>> DevolucionLlamada(
        [FromBody] DevolucionLlamadaSolicitud solicitud)
    {
        try
        {
            _logger.LogInformation("Callback OAuth recibido desde: {IP}", HttpContext.Connection.RemoteIpAddress);

            var resultado = await _devolucionLlamadaCasoDeUso.EjecutarAsync(solicitud);

            if (!resultado.EsExitoso)
            {
                return BadRequest(new RespuestaError(
                    mensaje: string.Join(", ", resultado.Errores),
                    codigoError: "CALLBACK_FALLIDO")
                {
                    IdTraza = HttpContext.TraceIdentifier
                });
            }

            return Ok(new RespuestaBase<TokenRespuesta>(
                datos: resultado.Valor!,
                esExitoso: true,
                mensaje: "Autenticación exitosa"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en callback OAuth");

            return StatusCode(500, new RespuestaError(
                mensaje: "Error interno del servidor",
                codigoError: "ERROR_INTERNO")
            {
                IdTraza = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Refresca un access token usando un refresh token válido
    /// </summary>
    /// <param name="solicitud">Refresh token</param>
    /// <returns>Nuevos tokens JWT (access y refresh)</returns>
    /// <response code="200">Token refrescado exitosamente</response>
    /// <response code="400">Refresh token inválido o expirado</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost("refrescar-token")]
    [ProducesResponseType(typeof(RespuestaBase<TokenRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<RespuestaBase<TokenRespuesta>>> RefrescarToken(
        [FromBody] RefrescarTokenSolicitud solicitud)
    {
        try
        {
            _logger.LogInformation("Solicitud de refresco de token desde: {IP}", HttpContext.Connection.RemoteIpAddress);

            var resultado = await _refrescarTokenCasoDeUso.EjecutarAsync(solicitud);

            if (!resultado.EsExitoso)
            {
                return BadRequest(new RespuestaError(
                    mensaje: string.Join(", ", resultado.Errores),
                    codigoError: "REFRESH_FALLIDO")
                {
                    IdTraza = HttpContext.TraceIdentifier
                });
            }

            return Ok(new RespuestaBase<TokenRespuesta>(
                datos: resultado.Valor!,
                esExitoso: true,
                mensaje: "Token refrescado exitosamente"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al refrescar token");

            return StatusCode(500, new RespuestaError(
                mensaje: "Error interno del servidor",
                codigoError: "ERROR_INTERNO")
            {
                IdTraza = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Cierra sesión invalidando el refresh token
    /// </summary>
    /// <param name="solicitud">Access token</param>
    /// <returns>Confirmación de cierre de sesión</returns>
    /// <response code="200">Sesión cerrada exitosamente</response>
    /// <response code="400">Token inválido</response>
    /// <response code="500">Error interno del servidor</response>
    [HttpPost("cerrar-sesion")]
    [ProducesResponseType(typeof(RespuestaBase<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<RespuestaBase<bool>>> CerrarSesion(
        [FromBody] CerrarSesionSolicitud solicitud)
    {
        try
        {
            _logger.LogInformation("Solicitud de cierre de sesión desde: {IP}", HttpContext.Connection.RemoteIpAddress);

            var resultado = await _cerrarSesionCasoDeUso.EjecutarAsync(solicitud);

            if (!resultado.EsExitoso)
            {
                return BadRequest(new RespuestaError(
                    mensaje: string.Join(", ", resultado.Errores),
                    codigoError: "LOGOUT_FALLIDO")
                {
                    IdTraza = HttpContext.TraceIdentifier
                });
            }

            return Ok(new RespuestaBase<bool>(
                datos: resultado.Valor,
                esExitoso: true,
                mensaje: "Sesión cerrada exitosamente"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cerrar sesión");

            return StatusCode(500, new RespuestaError(
                mensaje: "Error interno del servidor",
                codigoError: "ERROR_INTERNO")
            {
                IdTraza = HttpContext.TraceIdentifier
            });
        }
    }
}
